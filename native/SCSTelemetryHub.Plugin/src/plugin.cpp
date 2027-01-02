#include "telemetry_shared.hpp"
#include "sdk_output.hpp"
#include "diagnostics.hpp"

#include <Windows.h>
#include <scssdk_telemetry.h>
#include <eurotrucks2/scssdk_eut2.h>
#include <eurotrucks2/scssdk_telemetry_eut2.h>
#include <amtrucks/scssdk_ats.h>
#include <amtrucks/scssdk_telemetry_ats.h>

#include <cmath>
#include <cstring>
#include <cwchar>

namespace
{
using namespace scs_telemetry_hub;

HANDLE mapping_handle = nullptr;
HANDLE snapshot_mutex = nullptr;
telemetry_mapping* shared = nullptr;
telemetry_snapshot current{};
std::uint64_t sequence = 0;
ULONGLONG last_publish = 0;

float channel_float(const char* name, snapshot_flags known)
{
    const auto value = sdk_output::channel(name);
    if (!value || value->type != SCS_VALUE_TYPE_float || !std::isfinite(value->value_float.value)) return 0;
    current.flags |= known;
    return value->value_float.value;
}

void channel_bool(const char* name, snapshot_flags known, snapshot_flags enabled)
{
    const auto value = sdk_output::channel(name);
    if (!value || value->type != SCS_VALUE_TYPE_bool) return;
    current.flags |= known;
    if (value->value_bool.value) current.flags |= enabled;
}

void close_mapping()
{
    if (shared) UnmapViewOfFile(shared);
    if (mapping_handle) CloseHandle(mapping_handle);
    if (snapshot_mutex) CloseHandle(snapshot_mutex);
    shared = nullptr;
    mapping_handle = nullptr;
    snapshot_mutex = nullptr;
}

bool open_mapping(const wchar_t* name)
{
    wchar_t mutex_name[96];
    if (swprintf_s(mutex_name, L"%ls.lock", name) < 0) return false;
    snapshot_mutex = CreateMutexW(nullptr, FALSE, mutex_name);
    if (!snapshot_mutex) return false;

    mapping_handle = CreateFileMappingW(INVALID_HANDLE_VALUE, nullptr, PAGE_READWRITE,
        0, static_cast<DWORD>(sizeof(telemetry_mapping)), name);
    if (!mapping_handle || GetLastError() == ERROR_ALREADY_EXISTS) return false;

    shared = static_cast<telemetry_mapping*>(MapViewOfFile(mapping_handle, FILE_MAP_WRITE,
        0, 0, sizeof(telemetry_mapping)));
    return shared != nullptr;
}

void publish()
{
    const auto tick = GetTickCount64();
    if (sequence && tick - last_publish < 90) return;

    const auto& json = sdk_output::serialize();
    const bool json_fits = json.size() <= sdk_json_capacity;
    current.flags &= paused | vehicle_present;
    current.speed_mps = channel_float(SCS_TELEMETRY_TRUCK_CHANNEL_speed, speed_known);
    current.engine_rpm = channel_float(SCS_TELEMETRY_TRUCK_CHANNEL_engine_rpm, rpm_known);
    const auto gear = sdk_output::channel(SCS_TELEMETRY_TRUCK_CHANNEL_engine_gear);
    const bool gear_available = gear && gear->type == SCS_VALUE_TYPE_s32;
    current.gear = gear_available ? gear->value_s32.value : 0;
    if (gear_available) current.flags |= gear_known;
    current.fuel_liters = channel_float(SCS_TELEMETRY_TRUCK_CHANNEL_fuel, fuel_known);
    current.steering = channel_float(SCS_TELEMETRY_TRUCK_CHANNEL_input_steering, steering_known);
    current.throttle = channel_float(SCS_TELEMETRY_TRUCK_CHANNEL_input_throttle, throttle_known);
    current.brake = channel_float(SCS_TELEMETRY_TRUCK_CHANNEL_input_brake, brake_known);
    channel_bool(SCS_TELEMETRY_TRUCK_CHANNEL_light_lblinker, left_indicator_known, left_indicator);
    channel_bool(SCS_TELEMETRY_TRUCK_CHANNEL_light_rblinker, right_indicator_known, right_indicator);

    // Drop this frame if the server is copying the previous one.
    const DWORD wait = WaitForSingleObject(snapshot_mutex, 0);
    if (wait != WAIT_OBJECT_0 && wait != WAIT_ABANDONED) return;

    FILETIME now;
    GetSystemTimePreciseAsFileTime(&now);
    const std::uint64_t ticks = (static_cast<std::uint64_t>(now.dwHighDateTime) << 32)
        | now.dwLowDateTime;
    constexpr std::uint64_t unix_epoch_microseconds = 11644473600000000ULL;
    shared->header = {protocol_magic, protocol_major, protocol_minor,
        static_cast<std::uint32_t>(sizeof(telemetry_header)),
        static_cast<std::uint32_t>(sizeof(telemetry_snapshot)), ++sequence,
        static_cast<std::int64_t>(ticks / 10 - unix_epoch_microseconds),
        static_cast<telemetry_capabilities>(static_cast<std::uint64_t>(telemetry_capabilities::vehicle)
            | static_cast<std::uint64_t>(telemetry_capabilities::sdk_output)
            | static_cast<std::uint64_t>(telemetry_capabilities::vehicle_field_availability))};
    shared->snapshot = current;
    shared->sdk_json_size = json_fits ? static_cast<std::uint32_t>(json.size()) : 0;
    if (json_fits) std::memcpy(shared->sdk_json, json.data(), json.size());
    ReleaseMutex(snapshot_mutex);
    last_publish = tick;
}

SCSAPI_VOID on_event(scs_event_t event, const void* info, scs_context_t) try
{
    switch (event)
    {
    case SCS_TELEMETRY_EVENT_frame_start:
        sdk_output::frame(*static_cast<const scs_telemetry_frame_start_t*>(info));
        break;
    case SCS_TELEMETRY_EVENT_frame_end:
        publish();
        break;
    case SCS_TELEMETRY_EVENT_paused:
        current.flags |= paused;
        break;
    case SCS_TELEMETRY_EVENT_started:
        current.flags &= ~paused;
        break;
    case SCS_TELEMETRY_EVENT_gameplay:
        sdk_output::gameplay(*static_cast<const scs_telemetry_gameplay_event_t*>(info));
        break;
    case SCS_TELEMETRY_EVENT_configuration:
    {
        const auto& config = *static_cast<const scs_telemetry_configuration_t*>(info);
        sdk_output::configuration(config);
        if (std::strcmp(config.id, SCS_TELEMETRY_CONFIG_truck) != 0) break;

        if (!config.attributes->name)
        {
            current = {.game = current.game, .flags = current.flags & paused};
            break;
        }

        current.flags |= vehicle_present;
        current.fuel_capacity_liters = 0;
        for (auto attribute = config.attributes; attribute->name; ++attribute)
        {
            if (std::strcmp(attribute->name, SCS_TELEMETRY_CONFIG_ATTRIBUTE_fuel_capacity) == 0
                && attribute->value.type == SCS_VALUE_TYPE_float)
            {
                current.fuel_capacity_liters = attribute->value.value_float.value;
                break;
            }
        }
        break;
    }
    }
}
catch (...)
{
    // Keep exceptions inside the DLL, across the game's C callback boundary.
}
}

SCSAPI_RESULT scs_telemetry_init(scs_u32_t version, const scs_telemetry_init_params_t* params) try
{
    if (version != SCS_TELEMETRY_VERSION_1_01 && version != SCS_TELEMETRY_VERSION_1_00)
        return SCS_RESULT_unsupported;

    const auto& sdk = *static_cast<const scs_telemetry_init_params_v100_t*>(params);
    const bool is_ets2 = std::strcmp(sdk.common.game_id, SCS_GAME_ID_EUT2) == 0;
    if (!is_ets2 && std::strcmp(sdk.common.game_id, SCS_GAME_ID_ATS) != 0)
        return SCS_RESULT_unsupported;

    current = {.game = is_ets2 ? 1U : 2U, .flags = paused};
    sequence = 0;
    if (!open_mapping(is_ets2 ? ets2_mapping_name : ats_mapping_name))
    {
        sdk.common.log(SCS_LOG_TYPE_error, "[SCS Telemetry Hub] Could not create shared memory.");
        close_mapping();
        return SCS_RESULT_generic_error;
    }

    constexpr scs_event_t events[] = {SCS_TELEMETRY_EVENT_frame_start, SCS_TELEMETRY_EVENT_frame_end, SCS_TELEMETRY_EVENT_paused,
        SCS_TELEMETRY_EVENT_started, SCS_TELEMETRY_EVENT_configuration};
    for (const auto event : events)
    {
        if (sdk.register_for_event(event, on_event, nullptr) != SCS_RESULT_ok)
        {
            sdk.common.log(SCS_LOG_TYPE_error, "[SCS Telemetry Hub] Could not subscribe to telemetry events.");
            close_mapping();
            return SCS_RESULT_generic_error;
        }
    }

    if (version == SCS_TELEMETRY_VERSION_1_01 &&
        sdk.register_for_event(SCS_TELEMETRY_EVENT_gameplay, on_event, nullptr) != SCS_RESULT_ok)
    {
        sdk.common.log(SCS_LOG_TYPE_error, "[SCS Telemetry Hub] Could not subscribe to gameplay events.");
        close_mapping();
        return SCS_RESULT_generic_error;
    }

    sdk_output::initialize(version, is_ets2 ? SCS_TELEMETRY_EUT2_GAME_VERSION_CURRENT
        : SCS_TELEMETRY_ATS_GAME_VERSION_CURRENT, sdk);
    try
    {
        std::wstring local_app_data(GetEnvironmentVariableW(L"LOCALAPPDATA", nullptr, 0), L'\0');
        const auto length = GetEnvironmentVariableW(L"LOCALAPPDATA",
            local_app_data.data(), static_cast<DWORD>(local_app_data.size()));
        if (length && length < local_app_data.size())
        {
            local_app_data.resize(length);
            diagnostics::start(std::filesystem::path(local_app_data) / L"SCSTelemetryHub", is_ets2,
                sdk_output::session_metadata());
        }
    }
    catch (...)
    {
        sdk.common.log(SCS_LOG_TYPE_warning, "[SCS Telemetry Hub] Could not start the diagnostics worker.");
    }

    sdk.common.log(SCS_LOG_TYPE_message, "[SCS Telemetry Hub] Live telemetry enabled.");
    return SCS_RESULT_ok;
}
catch (...)
{
    close_mapping();
    return SCS_RESULT_generic_error;
}

SCSAPI_VOID scs_telemetry_shutdown()
{
    diagnostics::stop();
    close_mapping();
}
