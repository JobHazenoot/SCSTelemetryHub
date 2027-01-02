#pragma once

#include <filesystem>
#include <string>
#include <string_view>

namespace scs_telemetry_hub::diagnostics
{
void start(const std::filesystem::path& data_directory, bool is_ets2, std::string_view session);
void stop();
bool enabled() noexcept;
bool sample_due() noexcept;
bool record(std::string_view session, std::string_view type, std::string_view json) noexcept;
}
