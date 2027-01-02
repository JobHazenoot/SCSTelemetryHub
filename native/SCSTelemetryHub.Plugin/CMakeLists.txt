cmake_minimum_required(VERSION 3.25)

project(SCSTelemetryHubPlugin VERSION 0.1.0 LANGUAGES CXX)

set(SCS_SDK_ROOT "${CMAKE_SOURCE_DIR}/external/scs-sdk" CACHE PATH "Extracted SCS Telemetry SDK")
if(NOT WIN32 OR NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
    message(FATAL_ERROR "The SCSTelemetryHub plugin requires Windows x64.")
endif()
if(NOT EXISTS "${SCS_SDK_ROOT}/include/scssdk_telemetry.h" OR
   NOT EXISTS "${SCS_SDK_ROOT}/sdk_license.txt")
    message(FATAL_ERROR "Extract the official SDK into external/scs-sdk or set SCS_SDK_ROOT. See README.md.")
endif()

add_library(SCSTelemetryHub.Plugin SHARED src/plugin.cpp src/sdk_output.cpp src/diagnostics.cpp src/plugin.def)

target_include_directories(SCSTelemetryHub.Plugin
    PUBLIC
        ${CMAKE_CURRENT_SOURCE_DIR}/include
)
target_include_directories(SCSTelemetryHub.Plugin SYSTEM PRIVATE "${SCS_SDK_ROOT}/include")

target_compile_features(SCSTelemetryHub.Plugin PRIVATE cxx_std_20)
target_compile_definitions(SCSTelemetryHub.Plugin PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)

if(MSVC)
    target_compile_options(SCSTelemetryHub.Plugin PRIVATE /W4 /WX /permissive-)
endif()

set_target_properties(SCSTelemetryHub.Plugin PROPERTIES
    OUTPUT_NAME "scs-telemetry-hub"
    MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>"
)

add_custom_command(TARGET SCSTelemetryHub.Plugin POST_BUILD
    COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${SCS_SDK_ROOT}/sdk_license.txt"
        "$<TARGET_FILE_DIR:SCSTelemetryHub.Plugin>/scs-sdk-license.txt"
)

if(BUILD_TESTING)
    add_executable(SCSTelemetryHub.Diagnostics.Tests tests/diagnostics_tests.cpp src/diagnostics.cpp src/sdk_output.cpp)
    target_include_directories(SCSTelemetryHub.Diagnostics.Tests PRIVATE src)
    target_include_directories(SCSTelemetryHub.Diagnostics.Tests SYSTEM PRIVATE "${SCS_SDK_ROOT}/include")
    target_compile_features(SCSTelemetryHub.Diagnostics.Tests PRIVATE cxx_std_20)
    target_compile_definitions(SCSTelemetryHub.Diagnostics.Tests PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)
    add_test(NAME native-diagnostics COMMAND SCSTelemetryHub.Diagnostics.Tests)
    set_tests_properties(native-diagnostics PROPERTIES TIMEOUT 25)
endif()
