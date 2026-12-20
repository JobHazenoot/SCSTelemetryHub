#pragma once

#include <cstdint>
#include <type_traits>

namespace scs_telemetry_hub
{
inline constexpr std::uint32_t protocol_magic = 0x53435448U;
inline constexpr std::uint16_t protocol_major = 1U;
inline constexpr std::uint16_t protocol_minor = 0U;
inline constexpr wchar_t windows_mapping_name[] = L"Local\\SCSTelemetryHub.v1";

enum class telemetry_capabilities : std::uint64_t
{
    none = 0,
    vehicle = 1ULL << 0,
    trailers = 1ULL << 1,
    wheels = 1ULL << 2,
    navigation = 1ULL << 3,
    job = 1ULL << 4,
    gameplay_events = 1ULL << 5,
    input_devices = 1ULL << 6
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
} // namespace scs_telemetry_hub
