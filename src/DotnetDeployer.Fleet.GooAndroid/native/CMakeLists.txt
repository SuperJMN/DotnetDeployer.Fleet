cmake_minimum_required(VERSION 3.14)
project(fleetgpu C CXX)

set(CMAKE_CXX_STANDARD 20)
add_link_options(-s -Wl,-z,max-page-size=16384)

add_subdirectory(${ADRENOTOOLS} adrenotools)

add_library(vulkan SHARED stand-in.c)
add_library(fleetgpu SHARED driver.cpp)
target_link_libraries(fleetgpu adrenotools log dl)
