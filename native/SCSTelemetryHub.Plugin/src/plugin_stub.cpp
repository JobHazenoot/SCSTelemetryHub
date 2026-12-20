#include "telemetry_shared.hpp"

#include <cstdint>

#if defined(_WIN32)
#define SCTH_EXPORT extern "C" __declspec(dllexport)
#else
#define SCTH_EXPORT extern "C" __attribute__((visibility("default")))
#endif

// Temporary build probe. The SCS SDK entry point will replace this export in
// the next milestone; this DLL must not yet be installed into a game.
SCTH_EXPORT std::uint32_t scs_telemetry_hub_protocol_version()
{
    return (static_cast<std::uint32_t>(scs_telemetry_hub::protocol_major) << 16U)
        | scs_telemetry_hub::protocol_minor;
}
