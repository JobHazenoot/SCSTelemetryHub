cmake_minimum_required(VERSION 3.25)

project(SCSTelemetryHubNative LANGUAGES CXX)

option(BUILD_TESTING "Build native diagnostics tests" OFF)
include(CTest)
add_subdirectory(native/SCSTelemetryHub.Plugin)
