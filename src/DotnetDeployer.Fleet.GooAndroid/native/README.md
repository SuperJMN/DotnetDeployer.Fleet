# Experiment: a Vulkan driver inside the app

Not for release. On a phone whose Adreno driver is older than Vulkan 1.3, the app loads its own copy of
Mesa's Turnip through [libadrenotools](https://github.com/bylaws/libadrenotools), and gives it to Goo by
loading a stand-in `libvulkan.so` before Goo asks for one.

- `src/driver.cpp`: tries the system driver, then the bundled one, and puts the stand-in in place.
- `src/shim.c`: the stand-in.
- `src/cross.txt`: Meson cross file for Turnip, built from Mesa 26.3.3 with
  `-Dplatforms=android -Dplatform-sdk-version=33 -Dandroid-stub=true -Dgallium-drivers= -Dvulkan-drivers=freedreno -Dfreedreno-kmds=kgsl -Degl=disabled -Dglx=disabled -Dllvm=disabled -Dzstd=disabled`.
- `x86_64/`: built libraries for the emulator, which has no Adreno. There `BundledDriver` forces the
  stand-in over the system driver, to test only that Goo takes it. Pass 0 instead of 1 for a phone.

For a phone, put in `arm64-v8a/` the libraries CMake builds, `libhook_impl.so` and `libmain_hook.so` from
libadrenotools, and `libvulkan_freedreno.so`. CMake expects libadrenotools in `native/at`.
