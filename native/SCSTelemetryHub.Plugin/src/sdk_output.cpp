#include "sdk_output.hpp"
#include "diagnostics.hpp"

#include <common/scssdk_telemetry_common_channels.h>
#include <common/scssdk_telemetry_common_configs.h>
#include <common/scssdk_telemetry_job_common_channels.h>
#include <common/scssdk_telemetry_trailer_common_channels.h>
#include <common/scssdk_telemetry_truck_common_channels.h>

#include <charconv>
#include <chrono>
#include <cmath>
#include <deque>
#include <map>
#include <string_view>
#include <type_traits>

namespace scs_telemetry_hub::sdk_output
{
namespace
{
enum class indices { scalar, wheels, selectors };
struct definition
{
    const char* name;
    scs_value_type_t type;
    indices index_kind;
};
constexpr definition definitions[] = {
#include "sdk_channels.inc"
};
static_assert(std::size(definitions) == 109);

struct channel_sample
{
    bool available = false;
    scs_value_t value{};
};
struct channel_series
{
    scs_value_type_t type;
    indices index_kind;
    std::string configuration_id;
    scs_u32_t count = 0;
    std::map<scs_u32_t, channel_sample> values;
};

std::map<std::string, channel_series, std::less<>> channels;
std::map<std::string, std::string, std::less<>> configs;
std::deque<std::string> events;
scs_telemetry_register_for_channel_t register_channel = nullptr;
scs_telemetry_unregister_from_channel_t unregister_channel = nullptr;
std::string metadata;
std::string output;
std::map<std::string, scs_result_t, std::less<>> rejected_channels;
scs_telemetry_frame_start_t timings{};
std::uint64_t event_sequence = 0;
constexpr std::size_t event_history_size = 128;

auto now_microseconds()
{
    return std::chrono::duration_cast<std::chrono::microseconds>(
        std::chrono::system_clock::now().time_since_epoch()).count();
}

template<typename T>
void number(std::string& json, T value)
{
    if constexpr (std::is_floating_point_v<T>)
    {
        if (!std::isfinite(value))
        {
            json += "null";
            return;
        }
    }
    char buffer[64];
    const auto result = std::to_chars(buffer, buffer + sizeof(buffer), value);
    if (result.ec == std::errc{}) json.append(buffer, result.ptr);
    else json += "null";
}

void quoted(std::string& json, std::string_view value)
{
    constexpr char hex[] = "0123456789abcdef";
    json += '"';
    for (const unsigned char character : value)
    {
        if (character == '"' || character == '\\') json += '\\';
        if (character < 0x20)
        {
            json += "\\u00";
            json += hex[character >> 4];
            json += hex[character & 15];
        }
        else json += static_cast<char>(character);
    }
    json += '"';
}

void member(std::string& json, std::string_view name, bool& first)
{
    if (!first) json += ',';
    first = false;
    quoted(json, name);
    json += ':';
}

template<typename T>
void vector(std::string& json, const T& v)
{
    json += R"({"x":)";
    number(json, v.x);
    json += R"(,"y":)";
    number(json, v.y);
    json += R"(,"z":)";
    number(json, v.z);
    json += '}';
}

void orientation(std::string& json, const scs_value_euler_t& v)
{
    json += R"({"heading":)";
    number(json, v.heading);
    json += R"(,"pitch":)";
    number(json, v.pitch);
    json += R"(,"roll":)";
    number(json, v.roll);
    json += '}';
}

template<typename T>
void placement(std::string& json, const T& v)
{
    json += R"({"position":)";
    vector(json, v.position);
    json += R"(,"orientation":)";
    orientation(json, v.orientation);
    json += '}';
}

void value_json(std::string& json, const scs_value_t& v)
{
    switch (v.type)
    {
    case SCS_VALUE_TYPE_bool: json += v.value_bool.value ? "true" : "false"; break;
    case SCS_VALUE_TYPE_s32: number(json, v.value_s32.value); break;
    case SCS_VALUE_TYPE_u32: number(json, v.value_u32.value); break;
    case SCS_VALUE_TYPE_s64: number(json, v.value_s64.value); break;
    case SCS_VALUE_TYPE_u64: number(json, v.value_u64.value); break;
    case SCS_VALUE_TYPE_float: number(json, v.value_float.value); break;
    case SCS_VALUE_TYPE_double: number(json, v.value_double.value); break;
    case SCS_VALUE_TYPE_string: quoted(json, v.value_string.value); break;
    case SCS_VALUE_TYPE_fvector: vector(json, v.value_fvector); break;
    case SCS_VALUE_TYPE_dvector: vector(json, v.value_dvector); break;
    case SCS_VALUE_TYPE_euler: orientation(json, v.value_euler); break;
    case SCS_VALUE_TYPE_fplacement: placement(json, v.value_fplacement); break;
    case SCS_VALUE_TYPE_dplacement: placement(json, v.value_dplacement); break;
    default: json += "null"; break;
    }
}

void attributes_json(std::string& json, const scs_named_value_t* attributes)
{
    std::map<std::string_view, std::map<scs_u32_t, const scs_value_t*>> groups;
    for (auto item = attributes; item->name; ++item)
        groups[item->name][item->index] = &item->value;

    json += '{';
    bool first = true;
    for (const auto& [name, values] : groups)
    {
        member(json, name, first);
        const auto scalar = values.find(SCS_U32_NIL);
        if (scalar != values.end())
        {
            value_json(json, *scalar->second);
            continue;
        }

        json += '{';
        bool first_index = true;
        for (const auto& [index, value] : values)
        {
            member(json, std::to_string(index), first_index);
            value_json(json, *value);
        }
        json += '}';
    }
    json += '}';
}

SCSAPI_VOID on_channel(scs_string_t, scs_u32_t, const scs_value_t* sample, scs_context_t context)
{
    auto& target = *static_cast<channel_sample*>(context);
    target.available = sample != nullptr;
    if (sample) target.value = *sample;
}

void subscribe(const std::string& name, channel_series& series, scs_u32_t index)
{
    auto [entry, inserted] = series.values.try_emplace(index);
    if (!inserted) return;
    const auto result = register_channel(name.c_str(), index, series.type, SCS_TELEMETRY_CHANNEL_FLAG_no_value,
        on_channel, &entry->second);
    if (result != SCS_RESULT_ok)
    {
        rejected_channels.insert_or_assign(name, result);
        series.values.erase(entry);
    }
}

void add_channel(std::string name, const definition& def, std::string configuration_id)
{
    auto entry = channels.try_emplace(std::move(name),
        channel_series{def.type, def.index_kind, std::move(configuration_id), 0, {}}).first;
    if (def.index_kind == indices::scalar) subscribe(entry->first, entry->second, SCS_U32_NIL);
}

void resize_series(const std::string& name, channel_series& series, scs_u32_t count)
{
    for (scs_u32_t index = series.count; index < count; ++index)
        subscribe(name, series, index);
    for (auto entry = series.values.lower_bound(count); entry != series.values.end();)
    {
        entry->second.available = false;
        if (unregister_channel &&
            unregister_channel(name.c_str(), entry->first, series.type) == SCS_RESULT_ok)
            entry = series.values.erase(entry);
        else ++entry;
    }
    series.count = count;
}
}

void initialize(scs_u32_t version, scs_u32_t expected_game_version, const scs_telemetry_init_params_v100_t& sdk)
{
    channels.clear();
    configs.clear();
    events.clear();
    rejected_channels.clear();
    event_sequence = 0;
    timings = {};
    register_channel = sdk.register_for_channel;
    unregister_channel = sdk.unregister_from_channel;
    output.reserve(128 * 1024);
    metadata = R"({"gameName":)";
    quoted(metadata, sdk.common.game_name ? sdk.common.game_name : sdk.common.game_id);
    metadata += R"(,"gameId":)";
    quoted(metadata, sdk.common.game_id);
    metadata += R"(,"gameVersion":)";
    number(metadata, sdk.common.game_version);
    metadata += R"(,"apiVersion":)";
    number(metadata, version);
    metadata += R"(,"pluginApiVersion":)";
    number(metadata, SCS_TELEMETRY_VERSION_CURRENT);
    metadata += R"(,"expectedGameApiVersion":)";
    number(metadata, expected_game_version);
    metadata += R"(,"sdkRelease":"1.17")";
    metadata += R"(,"sessionStartedUnixMicroseconds":)";
    number(metadata, now_microseconds());
    for (const auto& def : definitions)
    {
        const std::string_view name = def.name;
        if (!name.starts_with("trailer."))
        {
            add_channel(def.name, def, def.index_kind == indices::selectors ? "hshifter" : "truck");
            continue;
        }

        add_channel(def.name, def, "trailer");
        for (int i = 0; i < SCS_TELEMETRY_trailers_count; ++i)
        {
            auto prefix = "trailer." + std::to_string(i);
            add_channel(prefix + std::string(name.substr(7)), def, prefix);
        }
    }
}

const std::string& session_metadata() { return metadata; }

void configuration(const scs_telemetry_configuration_t& config)
{
    auto& json = configs[config.id];
    json.clear();
    attributes_json(json, config.attributes);

    scs_u32_t count = 0;
    for (auto item = config.attributes; item->name; ++item)
    {
        const std::string_view name = item->name;
        if (item->value.type == SCS_VALUE_TYPE_u32 &&
            (name == SCS_TELEMETRY_CONFIG_ATTRIBUTE_wheel_count ||
             name == SCS_TELEMETRY_CONFIG_ATTRIBUTE_selector_count))
            count = item->value.value_u32.value;
    }
    for (auto& [name, series] : channels)
        if (series.index_kind != indices::scalar && series.configuration_id == config.id)
            resize_series(name, series, count);

    if (diagnostics::enabled())
    {
        std::string record = R"({"id":)";
        quoted(record, config.id);
        record += R"(,"attributes":)" + json + '}';
        diagnostics::record(metadata, "configuration", record);
    }
}

void gameplay(const scs_telemetry_gameplay_event_t& event)
{
    std::string json = R"({"sequence":)";
    number(json, ++event_sequence);
    json += R"(,"id":)";
    quoted(json, event.id);
    json += R"(,"attributes":)";
    attributes_json(json, event.attributes);
    json += '}';
    events.push_back(json);
    if (events.size() > event_history_size) events.pop_front();

    diagnostics::record(metadata, "gameplay", json);
}

void frame(const scs_telemetry_frame_start_t& frame)
{
    timings = frame;
}

const scs_value_t* channel(const char* name)
{
    const auto series = channels.find(name);
    if (series == channels.end()) return nullptr;
    const auto value = series->second.values.find(SCS_U32_NIL);
    return value != series->second.values.end() && value->second.available ? &value->second.value : nullptr;
}

const std::string& serialize()
{
    output.assign(metadata);
    output += R"(,"frame":{"flags":)";
    number(output, timings.flags);
    output += R"(,"renderTime":)";
    number(output, timings.render_time);
    output += R"(,"simulationTime":)";
    number(output, timings.simulation_time);
    output += R"(,"pausedSimulationTime":)";
    number(output, timings.paused_simulation_time);
    output += R"(},"channels":{)";
    bool first = true;
    for (const auto& [name, series] : channels)
    {
        if (series.index_kind == indices::scalar)
        {
            const auto value = series.values.find(SCS_U32_NIL);
            if (value == series.values.end() || !value->second.available) continue;
            member(output, name, first);
            value_json(output, value->second.value);
            continue;
        }

        bool first_index = true;
        for (const auto& [index, sample] : series.values)
        {
            if (index >= series.count || !sample.available) continue;
            if (first_index)
            {
                member(output, name, first);
                output += '{';
            }
            member(output, std::to_string(index), first_index);
            value_json(output, sample.value);
        }
        if (!first_index) output += '}';
    }

    output += R"(},"configurations":{)";
    first = true;
    for (const auto& [id, config] : configs)
    {
        member(output, id, first);
        output += config;
    }
    if (diagnostics::sample_due())
    {
        // The dashboard history may contain events from before capture was enabled.
        std::string sample = "{";
        sample.append(output, metadata.size() + 1, std::string::npos);
        sample += R"(},"rejectedChannels":{)";
        first = true;
        for (const auto& [name, result] : rejected_channels)
        {
            member(sample, name, first);
            number(sample, result);
        }
        sample += "}}";
        diagnostics::record(metadata, "sample", sample);
    }
    output += R"(},"eventSequence":)";
    number(output, event_sequence);
    output += R"(,"events":[)";
    first = true;
    for (const auto& event : events)
    {
        if (!first) output += ',';
        first = false;
        output += event;
    }
    output += "]}";
    return output;
}
}
