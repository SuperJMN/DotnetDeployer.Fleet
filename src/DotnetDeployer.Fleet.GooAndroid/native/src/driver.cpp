#define VK_NO_PROTOTYPES
#include <vulkan/vulkan.h>
#include <dlfcn.h>
#include <stdio.h>
#include <string.h>
#include <string>
#include <unistd.h>
#include <android/log.h>
#ifdef __aarch64__
#include <adrenotools/driver.h>
#endif
#define LOG(...) __android_log_print(ANDROID_LOG_INFO, "FleetGpu", __VA_ARGS__)

static bool probe(PFN_vkGetInstanceProcAddr get, char *text, size_t size, uint32_t *version) {
    auto create = (PFN_vkCreateInstance)get(nullptr, "vkCreateInstance");
    if (!create) return false;
    VkApplicationInfo app{VK_STRUCTURE_TYPE_APPLICATION_INFO};
    app.apiVersion = VK_API_VERSION_1_3;
    VkInstanceCreateInfo info{VK_STRUCTURE_TYPE_INSTANCE_CREATE_INFO};
    info.pApplicationInfo = &app;
    VkInstance instance{};
    VkResult result = create(&info, nullptr, &instance);
    if (result != VK_SUCCESS) { snprintf(text, size, "vkCreateInstance: %d", result); return false; }
    auto list = (PFN_vkEnumeratePhysicalDevices)get(instance, "vkEnumeratePhysicalDevices");
    auto props = (PFN_vkGetPhysicalDeviceProperties)get(instance, "vkGetPhysicalDeviceProperties");
    auto destroy = (PFN_vkDestroyInstance)get(instance, "vkDestroyInstance");
    uint32_t count = 1;
    VkPhysicalDevice device{};
    result = list(instance, &count, &device);
    bool found = (result == VK_SUCCESS || result == VK_INCOMPLETE) && count > 0;
    if (found) {
        VkPhysicalDeviceProperties p{};
        props(device, &p);
        *version = p.apiVersion;
        snprintf(text, size, "%s, Vulkan %u.%u.%u", p.deviceName, VK_API_VERSION_MAJOR(p.apiVersion), VK_API_VERSION_MINOR(p.apiVersion), VK_API_VERSION_PATCH(p.apiVersion));
    } else snprintf(text, size, "no devices (%d)", result);
    destroy(instance, nullptr);
    return found;
}

// Returns 1 when Goo will get the bundled driver, 0 when it keeps the system one.
// force: use the stand-in even with the system driver, to test it on an emulator.
extern "C" __attribute__((visibility("default"))) int fleet_gpu_prepare(const char *libs, const char *driver, int force, char *text, int size) {
    char system[256] = "unknown", bundled[256] = "not tried";
    uint32_t version = 0;
    void *lib = dlopen("libvulkan.so", RTLD_NOW);
    auto get = lib ? (PFN_vkGetInstanceProcAddr)dlsym(lib, "vkGetInstanceProcAddr") : nullptr;
    if (get) probe(get, system, sizeof system, &version);
    PFN_vkGetInstanceProcAddr chosen = nullptr;
    if (version < VK_API_VERSION_1_3 && access("/dev/kgsl-3d0", F_OK) == 0) {
#ifdef __aarch64__
        std::string dir = std::string(libs) + "/";
        void *own = adrenotools_open_libvulkan(RTLD_NOW, ADRENOTOOLS_DRIVER_CUSTOM, nullptr, dir.c_str(), dir.c_str(), driver, nullptr, nullptr);
        auto ownGet = own ? (PFN_vkGetInstanceProcAddr)dlsym(own, "vkGetInstanceProcAddr") : nullptr;
        uint32_t ownVersion = 0;
        if (!ownGet) snprintf(bundled, sizeof bundled, "adrenotools could not open it: %s", dlerror() ?: "no reason");
        else if (probe(ownGet, bundled, sizeof bundled, &ownVersion) && ownVersion >= VK_API_VERSION_1_3) chosen = ownGet;
#endif
    }
    if (!chosen && force) chosen = get;
    int used = 0;
    if (chosen) {
        std::string path = std::string(libs) + "/libvulkan.so";
        void *shim = dlopen(path.c_str(), RTLD_NOW | RTLD_GLOBAL);
        auto use = shim ? (void (*)(void *))dlsym(shim, "fleet_vulkan_use") : nullptr;
        if (use) {
            use((void *)chosen);
            // What Goo will get when it asks for libvulkan.so.
            used = dlopen("libvulkan.so", RTLD_NOW) == shim;
            if (!used) LOG("another libvulkan.so answers first");
        } else LOG("stand-in not loaded: %s", dlerror());
    }
    snprintf(text, size, "System: %s\nBundled: %s\nStand-in: %s", system, bundled, used ? "yes" : "no");
    LOG("%s", text);
    return used;
}
