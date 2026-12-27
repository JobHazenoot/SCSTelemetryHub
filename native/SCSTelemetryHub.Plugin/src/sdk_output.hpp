#pragma once

#include <scssdk_telemetry.h>
#include <string>

namespace scs_telemetry_hub::sdk_output
{
void initialize(scs_u32_t version, const scs_telemetry_init_params_v100_t& sdk);
void configuration(const scs_telemetry_configuration_t& config);
void gameplay(const scs_telemetry_gameplay_event_t& event);
void frame(const scs_telemetry_frame_start_t& frame);
const scs_value_t* channel(const char* name);
const std::string& serialize();
}
