cmake_minimum_required(VERSION 3.25)

project(SCSTelemetryHubPlugin VERSION 0.1.0 LANGUAGES CXX)

add_library(SCSTelemetryHub.Plugin SHARED
    src/plugin_stub.cpp
)

target_include_directories(SCSTelemetryHub.Plugin
    PUBLIC
        ${CMAKE_CURRENT_SOURCE_DIR}/include
)

target_compile_features(SCSTelemetryHub.Plugin PRIVATE cxx_std_20)
target_compile_definitions(SCSTelemetryHub.Plugin PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)

if(MSVC)
    target_compile_options(SCSTelemetryHub.Plugin PRIVATE /W4 /WX /permissive-)
endif()

set_target_properties(SCSTelemetryHub.Plugin PROPERTIES
    OUTPUT_NAME "scs-telemetry-hub"
)
