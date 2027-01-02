#pragma once

#include <cstdint>
#include <cstddef>
#include <type_traits>

namespace scs_telemetry_hub
{
inline constexpr std::uint32_t protocol_magic = 0x53435448U;
inline constexpr std::uint16_t protocol_major = 1U;
inline constexpr std::uint16_t protocol_minor = 2U;
inline constexpr std::size_t sdk_json_capacity = 4 * 1024 * 1024;
inline constexpr wchar_t ets2_mapping_name[] = L"Local\\SCSTelemetryHub.v1.ets2";
inline constexpr wchar_t ats_mapping_name[] = L"Local\\SCSTelemetryHub.v1.ats";

enum class telemetry_capabilities : std::uint64_t
{
    none = 0,
    vehicle = 1ULL << 0,
    trailers = 1ULL << 1,
    wheels = 1ULL << 2,
    navigation = 1ULL << 3,
    job = 1ULL << 4,
    gameplay_events = 1ULL << 5,
    input_devices = 1ULL << 6,
    sdk_output = 1ULL << 7,
    vehicle_field_availability = 1ULL << 8
};

struct telemetry_header
{
    std::uint32_t magic;
    std::uint16_t protocol_major_version;
    std::uint16_t protocol_minor_version;
    std::uint32_t header_size;
    std::uint32_t snapshot_size;
    std::uint64_t sequence;
    std::int64_t timestamp_unix_microseconds;
    telemetry_capabilities capabilities;
};

static_assert(std::is_standard_layout_v<telemetry_header>);
static_assert(sizeof(telemetry_header) == 40);

enum snapshot_flags : std::uint32_t
{
    paused = 1U << 0,
    vehicle_present = 1U << 1,
    left_indicator = 1U << 2,
    right_indicator = 1U << 3,
    speed_known = 1U << 4,
    rpm_known = 1U << 5,
    gear_known = 1U << 6,
    fuel_known = 1U << 7,
    steering_known = 1U << 8,
    throttle_known = 1U << 9,
    brake_known = 1U << 10,
    left_indicator_known = 1U << 11,
    right_indicator_known = 1U << 12
};

struct telemetry_snapshot
{
    std::uint32_t game;
    std::uint32_t flags;
    float speed_mps;
    float engine_rpm;
    std::int32_t gear;
    float fuel_liters;
    float fuel_capacity_liters;
    float steering;
    float throttle;
    float brake;
};

struct telemetry_mapping
{
    telemetry_header header;
    telemetry_snapshot snapshot;
    std::uint32_t sdk_json_size;
    char sdk_json[sdk_json_capacity];
};

static_assert(sizeof(telemetry_snapshot) == 40);
static_assert(offsetof(telemetry_mapping, snapshot) == 40);
static_assert(offsetof(telemetry_mapping, sdk_json_size) == 80);
static_assert(offsetof(telemetry_mapping, sdk_json) == 84);
} // namespace scs_telemetry_hub
