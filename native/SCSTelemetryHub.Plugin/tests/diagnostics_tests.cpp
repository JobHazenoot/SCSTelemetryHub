#include "diagnostics.hpp"
#include "sdk_output.hpp"

#include <Windows.h>
#include <chrono>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include <thread>

namespace fs = std::filesystem;
namespace diagnostics = scs_telemetry_hub::diagnostics;
namespace sdk_output = scs_telemetry_hub::sdk_output;
using namespace std::chrono_literals;

void check(bool condition, const char* message)
{
    if (!condition) throw std::runtime_error(message);
}

bool wait_for(auto predicate)
{
    const auto deadline = std::chrono::steady_clock::now() + 3s;
    do
    {
        if (predicate()) return true;
        std::this_thread::sleep_for(20ms);
    } while (std::chrono::steady_clock::now() < deadline);
    return false;
}

std::string read(const fs::path& path)
{
    const auto file = CreateFileW(path.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE,
        nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (file == INVALID_HANDLE_VALUE) return {};
    LARGE_INTEGER size{};
    std::string text;
    if (GetFileSizeEx(file, &size) && size.QuadPart <= 4 * 1024 * 1024)
    {
        text.resize(static_cast<std::size_t>(size.QuadPart));
        DWORD bytes = 0;
        if (ReadFile(file, text.data(), static_cast<DWORD>(text.size()), &bytes, nullptr)) text.resize(bytes);
        else text.clear();
    }
    CloseHandle(file);
    return text;
}

SCSAPI_RESULT reject_channel(scs_string_t, scs_u32_t, scs_value_type_t, scs_u32_t,
    scs_telemetry_channel_callback_t, scs_context_t)
{
    return SCS_RESULT_not_found;
}

int main()
{
    const auto root = fs::temp_directory_path() / (L"scsthub-diagnostics-test-"
        + std::to_wstring(GetCurrentProcessId()) + L"-" + std::to_wstring(GetTickCount64()));
    int status = 0;
    try
    {
        check(fs::create_directory(root), "Could not create temporary diagnostics directory");
        const auto marker = root / L"diagnostics.enabled";
        const auto directory = root / L"logs";
        const auto ets = directory / L"ets2-telemetry.jsonl";
        scs_telemetry_init_params_v100_t sdk{};
        sdk.common.game_name = "ETS2";
        sdk.common.game_id = "eut2";
        sdk.common.game_version = SCS_MAKE_VERSION(1, 23);
        sdk.register_for_channel = reject_channel;
        sdk_output::initialize(SCS_TELEMETRY_VERSION_1_01, SCS_MAKE_VERSION(1, 22), sdk);
        const auto& session = sdk_output::session_metadata();
        diagnostics::start(root, true, session);
        std::this_thread::sleep_for(550ms);
        const scs_named_value_t empty[] = {{}};
        sdk_output::gameplay({"disabled", empty});
        check(!fs::exists(directory), "Recording was not off by default");

        std::ofstream{marker};
        check(wait_for([] { return diagnostics::enabled(); }), "Recording did not turn on");
        scs_named_value_t attributes[2]{};
        attributes[0].name = "passenger.satisfaction";
        attributes[0].index = SCS_U32_NIL;
        attributes[0].value.type = SCS_VALUE_TYPE_float;
        attributes[0].value.value_float.value = 0.75f;
        check(wait_for([&]
        {
            sdk_output::serialize();
            return read(ets).find("\"rejectedChannels\"") != std::string::npos;
        }), "Missing sample with rejected channel registrations");
        sdk_output::configuration({"bus_job", attributes});
        check(wait_for([&] { return read(ets).find("\"id\":\"bus_job\"") != std::string::npos; }),
            "Missing configuration record");
        check(wait_for([&] { return diagnostics::record(session, "gameplay", R"({"id":"bus_job.completed"})"); }),
            "Could not enqueue gameplay record");
        check(wait_for([&] { return read(ets).find("bus_job.completed") != std::string::npos; }),
            "Gameplay record was not written");
        check(read(ets).find("\"type\":\"captureStarted\"") != std::string::npos, "Missing capture metadata");
        const auto capture = read(ets);
        check(capture.find("\"passenger.satisfaction\":0.75") != std::string::npos, "Missing raw SDK attribute");
        check(capture.find("\"gameVersion\":65559") != std::string::npos, "Missing actual game API version");
        check(capture.find("\"expectedGameApiVersion\":65558") != std::string::npos, "Missing build-time game API version");

        fs::remove(marker);
        check(wait_for([] { return !diagnostics::enabled(); }), "Recording did not turn off");
        diagnostics::record(session, "gameplay", R"({"id":"disabled_again"})");
        const auto before_rotation = read(ets);
        check(before_rotation.find("disabled") == std::string::npos, "A disabled event was recorded");

        std::ofstream{marker};
        check(wait_for([] { return diagnostics::sample_due(); }), "No sample requested after re-enabling");
        check(!diagnostics::record(session, "sample", std::string(1024 * 1024, 'x')), "Oversize record accepted");
        check(wait_for([&] { return read(ets).find("\"type\":\"dropped\"") != std::string::npos; }),
            "Oversize record was not reported");

        // Wait for each record to be written so the test exercises file rotation rather than queue overflow.
        const auto payload = "\"" + std::string(900 * 1024, 'x') + "\"";
        for (int i = 0; i < 10; ++i)
        {
            const auto type = "rotation" + std::to_string(i);
            check(wait_for([&] { return diagnostics::record(session, type, payload); }), "Could not enqueue rotation record");
            if (!wait_for([&] { return read(ets).find(type) != std::string::npos; }))
                throw std::runtime_error("Missing rotation record " + type);
        }
        diagnostics::stop();
        int file_count = 0;
        for (const auto& entry : fs::directory_iterator(directory))
        {
            if (entry.path().extension() != L".jsonl") continue;
            ++file_count;
            check(entry.file_size() <= 4 * 1024 * 1024, "Rotated log exceeded the size limit");
        }
        check(file_count == 3, "Expected exactly three retained ETS2 log files");

        diagnostics::start(root, false, R"({"gameName":"ATS")");
        check(wait_for([] { return diagnostics::sample_due(); }), "ATS did not detect the same local switch");
        check(wait_for([] { return diagnostics::record(R"({"gameName":"ATS")", "gameplay", R"({"id":"ats-event"})"); }),
            "Could not enqueue ATS record");
        diagnostics::stop();
        const auto ats = read(directory / L"ats-telemetry.jsonl");
        check(ats.find("ats-event") != std::string::npos, "ATS did not flush its record on shutdown");
        check(read(ets).find("ats-event") == std::string::npos, "ATS and ETS2 logs were mixed");
    }
    catch (const std::exception& error)
    {
        std::cerr << error.what() << '\n';
        status = 1;
    }
    diagnostics::stop();
    std::error_code cleanup_error;
    const auto directory = root / L"logs";
    for (const auto& entry : fs::directory_iterator(directory, cleanup_error))
        fs::remove(entry.path(), cleanup_error);
    fs::remove(directory, cleanup_error);
    fs::remove(root / L"diagnostics.enabled", cleanup_error);
    fs::remove(root, cleanup_error);
    return status;
}
