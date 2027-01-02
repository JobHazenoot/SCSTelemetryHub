#pragma once

#include <scssdk_telemetry.h>
#include <string>

namespace scs_telemetry_hub::sdk_output
{
void initialize(scs_u32_t version, scs_u32_t expected_game_version, const scs_telemetry_init_params_v100_t& sdk);
const std::string& session_metadata();
void configuration(const scs_telemetry_configuration_t& config);
void gameplay(const scs_telemetry_gameplay_event_t& event);
void frame(const scs_telemetry_frame_start_t& frame);
const scs_value_t* channel(const char* name);
const std::string& serialize();
}
