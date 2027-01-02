#include "diagnostics.hpp"

#include <Windows.h>
#include <atomic>
#include <chrono>
#include <condition_variable>
#include <deque>
#include <memory>
#include <mutex>
#include <thread>

namespace scs_telemetry_hub::diagnostics
{
namespace
{
using namespace std::chrono_literals;
constexpr std::size_t max_file = 4 * 1024 * 1024;
constexpr std::size_t max_line = 1024 * 1024;
constexpr std::size_t max_queue = 4 * 1024 * 1024;
constexpr std::size_t max_records = 256;

struct handle
{
    HANDLE value;
    ~handle() { if (value != INVALID_HANDLE_VALUE) CloseHandle(value); }
    bool valid() const { return value != INVALID_HANDLE_VALUE; }
};

struct logger
{
    std::filesystem::path directory;
    std::wstring name;
    std::string session;
    std::atomic<bool> enabled = false;
    std::atomic<bool> sample_requested = false;
    std::atomic<std::uint64_t> dropped = 0;
    ULONGLONG next_sample = 0; // Accessed only by SDK callbacks.
    std::mutex gate;
    std::condition_variable changed;
    std::deque<std::string> pending;
    std::size_t pending_bytes = 0;
    bool stopping = false;
    std::thread worker;
};

// The SDK owns the lifecycle. Join the worker in SDK shutdown, outside the DLL loader lock.
logger* active = nullptr;

std::string line(std::string_view session, std::string_view type, std::string_view json)
{
    using namespace std::chrono;
    const auto now = duration_cast<microseconds>(system_clock::now().time_since_epoch()).count();
    std::string result;
    result.reserve(session.size() + json.size() + 100);
    result.append(session);
    result += R"(,"recordedUnixMicroseconds":)";
    result += std::to_string(now);
    result += R"(,"type":")";
    result.append(type);
    result += R"(","data":)";
    result.append(json);
    result += "}\n";
    return result;
}

bool rotate(const std::filesystem::path& directory, const std::wstring& name)
{
    const auto current = directory / (name + L".jsonl");
    const auto previous = directory / (name + L".1.jsonl");
    const auto oldest = directory / (name + L".2.jsonl");
    if (!MoveFileExW(previous.c_str(), oldest.c_str(), MOVEFILE_REPLACE_EXISTING)
        && GetLastError() != ERROR_FILE_NOT_FOUND) return false;
    return MoveFileExW(current.c_str(), previous.c_str(), MOVEFILE_REPLACE_EXISTING) != FALSE;
}

bool append(const logger& log, std::string_view record)
{
    const auto directory = log.directory / L"logs";
    std::error_code error;
    std::filesystem::create_directories(directory, error);
    if (error) return false;
    // Games use different files. The lock also protects rotation across Windows sessions.
    const auto lock_path = directory / (log.name + L".lock");
    const handle lock{CreateFileW(lock_path.c_str(), GENERIC_WRITE, 0,
        nullptr, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr)};
    if (!lock.valid()) return false;

    const auto path = directory / (log.name + L".jsonl");
    const auto write_record = [&]() -> int
    {
        const handle file{CreateFileW(path.c_str(), GENERIC_WRITE,
            FILE_SHARE_READ | FILE_SHARE_DELETE,
            nullptr, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr)};
        LARGE_INTEGER size{};
        if (!file.valid() || !SetFilePointerEx(file.value, {}, &size, FILE_END)) return -1;
        if (size.QuadPart + static_cast<LONGLONG>(record.size()) > static_cast<LONGLONG>(max_file)) return 0;
        DWORD written = 0;
        if (WriteFile(file.value, record.data(), static_cast<DWORD>(record.size()), &written, nullptr)
            && written == record.size()) return 1;
        if (SetFilePointerEx(file.value, size, nullptr, FILE_BEGIN)) SetEndOfFile(file.value);
        return -1;
    };
    const int written = write_record();
    return written == 1 || (written == 0 && rotate(directory, log.name) && write_record() == 1);
}

void run(logger& log) noexcept
{
    try
    {
        auto next_check = std::chrono::steady_clock::time_point{};
        for (;;)
        {
            std::deque<std::string> batch;
            bool stopping;
            {
                std::unique_lock lock(log.gate);
                log.changed.wait_until(lock, next_check, [&] { return log.stopping || !log.pending.empty(); });
                batch.swap(log.pending);
                log.pending_bytes = 0;
                stopping = log.stopping;
            }

            const auto now = std::chrono::steady_clock::now();
            if (!stopping && now >= next_check)
            {
                next_check = now + 500ms;
                std::error_code error;
                const bool enabled = std::filesystem::is_regular_file(log.directory / L"diagnostics.enabled", error);
                if (enabled && !log.enabled.exchange(true))
                {
                    if (!append(log, line(log.session, "captureStarted", "{}"))) ++log.dropped;
                    log.sample_requested = true;
                }
                if (!enabled) log.enabled = false;
            }
            if (log.enabled || stopping)
            {
                const auto dropped = log.dropped.exchange(0);
                if (dropped && !append(log, line(log.session, "dropped",
                    "{\"records\":" + std::to_string(dropped) + "}"))) log.dropped += dropped;
            }
            for (const auto& record : batch)
                if (!append(log, record)) ++log.dropped;
            if (stopping) break;
        }
    }
    catch (...) { log.enabled = false; }
}
}

void start(const std::filesystem::path& data_directory, bool is_ets2, std::string_view session)
{
    if (data_directory.empty() || active) return;
    auto log = std::make_unique<logger>();
    log->directory = data_directory;
    log->name = is_ets2 ? L"ets2-telemetry" : L"ats-telemetry";
    log->session = session;
    log->worker = std::thread([state = log.get()] { run(*state); });
    active = log.release();
}

void stop()
{
    if (!active) return;
    std::unique_ptr<logger> log(active);
    active = nullptr;
    {
        std::scoped_lock lock(log->gate);
        log->stopping = true;
    }
    log->changed.notify_one();
    log->worker.join();
}

bool enabled() noexcept
{
    return active && active->enabled;
}

bool sample_due() noexcept
{
    if (!enabled()) return false;
    const auto now = GetTickCount64();
    if (!active->sample_requested.exchange(false) && now < active->next_sample) return false;
    active->next_sample = now + 30'000;
    return true;
}

bool record(std::string_view session, std::string_view type, std::string_view json) noexcept try
{
    if (!enabled()) return false;
    if (session.size() + type.size() + json.size() + 100 > max_line)
    {
        ++active->dropped;
        return false;
    }
    auto entry = line(session, type, json);
    {
        std::unique_lock lock(active->gate, std::try_to_lock);
        if (!lock || active->pending.size() >= max_records || active->pending_bytes + entry.size() > max_queue)
        {
            ++active->dropped;
            return false;
        }
        active->pending.push_back(std::move(entry));
        active->pending_bytes += active->pending.back().size();
    }
    active->changed.notify_one();
    return true;
}
catch (...)
{
    ++active->dropped;
    return false;
}
}
