// Takes the place of the system's libvulkan.so inside this app, so that Goo gets the bundled driver.
typedef void (*function)(void);
typedef function (*get_proc)(void *, const char *);
#define API __attribute__((visibility("default")))

static get_proc real;

API void fleet_vulkan_use(void *proc) { real = (get_proc)proc; }

API function vkGetInstanceProcAddr(void *instance, const char *name) { return real ? real(instance, name) : 0; }
