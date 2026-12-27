# A Vulkan driver inside the app

Goo draws with the GPU only where there is Vulkan 1.3. Some capable phones come with an older driver, such
as the Xiaomi 12T Pro (Adreno 730, Vulkan 1.1), and there Goo draws with the CPU. For them the app
brings [Turnip](https://docs.mesa3d.org/drivers/freedreno.html), Mesa's driver for Adreno GPUs. It
needs no root and does not touch the phone's own driver.

How it gets to Goo:

1. `BundledDriver.cs` acts only on arm64 devices without Vulkan 1.3, before Goo opens its window.
2. `driver.cpp` opens a private copy of Android's Vulkan loader that uses Turnip, through
   [libadrenotools](https://github.com/bylaws/libadrenotools), and checks that it offers Vulkan 1.3.
3. It then loads `stand-in.c`, built as `libvulkan.so`. When Goo asks for the library of that name it
   gets this one, which passes the calls on to the private loader.

If any step fails, nothing changes and Goo draws with the CPU. If the app closes twice in a row before
drawing, it stops trying until it is updated or reinstalled.

Goo has no public way to choose the driver, so check this again on every update of Goo: Settings shows
what it draws with.

## Libraries

`arm64-v8a/` holds what `build.sh` builds, from fixed commits of Mesa 26.3.3 and libadrenotools. Their
licenses travel in the app, in `Assets/licenses`. To build them again, on Linux:

```bash
./build.sh ~/Android/Sdk/ndk/27.2.12479018
```
