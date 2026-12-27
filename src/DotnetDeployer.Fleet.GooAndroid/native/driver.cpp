#define VK_NO_PROTOTYPES
#include <adrenotools/driver.h>
#include <android/log.h>
#include <dlfcn.h>
#include <string>
#include <unistd.h>
#include <vulkan/vulkan.h>

#define LOG(...) __android_log_print(ANDROID_LOG_INFO, "FleetGpu", __VA_ARGS__)

/// Whether a Vulkan loader finds a device with Vulkan 1.3, which Goo needs.
static bool offers_vulkan_13(PFN_vkGetInstanceProcAddr get) {
    auto create = (PFN_vkCreateInstance)get(nullptr, "vkCreateInstance");
    if (!create)
        return false;

    VkApplicationInfo app{VK_STRUCTURE_TYPE_APPLICATION_INFO};
    app.apiVersion = VK_API_VERSION_1_3;
    VkInstanceCreateInfo info{VK_STRUCTURE_TYPE_INSTANCE_CREATE_INFO};
    info.pApplicationInfo = &app;
    VkInstance instance{};
    if (VkResult result = create(&info, nullptr, &instance); result != VK_SUCCESS) {
        LOG("vkCreateInstance: %d", result);
        return false;
    }

    auto list = (PFN_vkEnumeratePhysicalDevices)get(instance, "vkEnumeratePhysicalDevices");
    auto describe = (PFN_vkGetPhysicalDeviceProperties)get(instance, "vkGetPhysicalDeviceProperties");
    auto destroy = (PFN_vkDestroyInstance)get(instance, "vkDestroyInstance");
    uint32_t count = 1;
    VkPhysicalDevice device{};
    VkResult result = list(instance, &count, &device);
    VkPhysicalDeviceProperties properties{};
    if ((result == VK_SUCCESS || result == VK_INCOMPLETE) && count > 0) {
        describe(device, &properties);
        LOG("%s, Vulkan %u.%u", properties.deviceName, VK_API_VERSION_MAJOR(properties.apiVersion), VK_API_VERSION_MINOR(properties.apiVersion));
    } else {
        LOG("No Vulkan devices: %d", result);
    }
    destroy(instance, nullptr);
    return properties.apiVersion >= VK_API_VERSION_1_3;
}

/// Makes the bundled driver answer when this app asks for libvulkan.so. Returns 0, and changes nothing,
/// where it does not work.
extern "C" __attribute__((visibility("default"))) int fleet_use_bundled_driver(const char *libraries) {
    // The kernel's door to Adreno GPUs, the only ones Turnip draws with.
    if (access("/dev/kgsl-3d0", F_OK) != 0)
        return 0;

    auto directory = std::string(libraries) + "/";
    void *loader = adrenotools_open_libvulkan(RTLD_NOW, ADRENOTOOLS_DRIVER_CUSTOM, nullptr, directory.c_str(), directory.c_str(),
                                              "libvulkan_freedreno.so", nullptr, nullptr);
    auto get = loader ? (PFN_vkGetInstanceProcAddr)dlsym(loader, "vkGetInstanceProcAddr") : nullptr;
    if (!get || !offers_vulkan_13(get)) {
        LOG("The bundled driver does not work here");
        return 0;
    }

    void *standIn = dlopen((directory + "libvulkan.so").c_str(), RTLD_NOW | RTLD_GLOBAL);
    auto use = standIn ? (void (*)(void *))dlsym(standIn, "fleet_vulkan_use") : nullptr;
    if (!use) {
        LOG("The stand-in does not load: %s", dlerror());
        return 0;
    }

    use((void *)get);
    return 1;
}
