#!/usr/bin/env bash
# Builds the libraries in arm64-v8a/. Needs git, cmake, ninja, meson, bison, flex, glslang and Python's
# mako, packaging and pyyaml. Usage: build.sh <Android NDK 27 folder>
set -euo pipefail

ndk=$(realpath "$1")
here=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir -p "$here/arm64-v8a" "$work/no-packages"

fetch() { # folder, repository, commit
    git init -q "$work/$1"
    git -C "$work/$1" fetch -q --depth 1 "$2" "$3"
    git -C "$work/$1" checkout -q FETCH_HEAD
}

fetch adrenotools https://github.com/bylaws/libadrenotools 8fae8ce254dfc1344527e05301e43f37dea2df80
git -C "$work/adrenotools" submodule update -q --init
fetch mesa "${MESA:-https://gitlab.freedesktop.org/mesa/mesa.git}" fdf425f62482414d8de33b623f2519819b5cb6a0 # 26.3.3

cmake -S "$here" -B "$work/fleetgpu" -G Ninja -DADRENOTOOLS="$work/adrenotools" -DCMAKE_BUILD_TYPE=Release \
    -DCMAKE_TOOLCHAIN_FILE="$ndk/build/cmake/android.toolchain.cmake" -DANDROID_ABI=arm64-v8a -DANDROID_PLATFORM=33 -DANDROID_STL=c++_static
cmake --build "$work/fleetgpu"

tools=$ndk/toolchains/llvm/prebuilt/linux-x86_64/bin
cat > "$work/cross.txt" <<EOF
[binaries]
ar = '$tools/llvm-ar'
c = ['$tools/aarch64-linux-android33-clang']
cpp = ['$tools/aarch64-linux-android33-clang++', '-fno-exceptions', '-fno-unwind-tables', '-fno-asynchronous-unwind-tables']
c_ld = 'lld'
cpp_ld = 'lld'
strip = '$tools/llvm-strip'
pkg-config = ['env', 'PKG_CONFIG_LIBDIR=$work/no-packages', 'pkg-config']
[built-in options]
c_link_args = ['-Wl,-z,max-page-size=16384']
cpp_link_args = ['-static-libstdc++', '-Wl,-z,max-page-size=16384']
[host_machine]
system = 'android'
cpu_family = 'aarch64'
cpu = 'armv8'
endian = 'little'
EOF
meson setup "$work/turnip" "$work/mesa" --cross-file "$work/cross.txt" -Dbuildtype=release -Dstrip=true \
    -Dplatforms=android -Dplatform-sdk-version=33 -Dandroid-stub=true -Dgallium-drivers= -Dvulkan-drivers=freedreno \
    -Dfreedreno-kmds=kgsl -Dvulkan-beta=true -Degl=disabled -Dglx=disabled -Dllvm=disabled -Dzstd=disabled
ninja -C "$work/turnip" src/freedreno/vulkan/libvulkan_freedreno.so

"$tools/llvm-strip" "$work/turnip/src/freedreno/vulkan/libvulkan_freedreno.so"
cp "$work"/fleetgpu/lib{fleetgpu,vulkan}.so "$work"/fleetgpu/adrenotools/src/hook/lib{hook_impl,main_hook}.so \
    "$work/turnip/src/freedreno/vulkan/libvulkan_freedreno.so" "$here/arm64-v8a/"
