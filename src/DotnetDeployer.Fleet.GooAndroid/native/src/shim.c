// Stands in for the system libvulkan.so inside this app, so that Goo finds the bundled driver.
typedef void (*fn)(void);
typedef fn (*get_proc)(void *, const char *);
static get_proc real;
__attribute__((visibility("default"))) void fleet_vulkan_use(void *proc) { real = (get_proc)proc; }
__attribute__((visibility("default"))) fn vkGetInstanceProcAddr(void *instance, const char *name) { return real ? real(instance, name) : 0; }
