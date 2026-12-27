using System.Runtime.InteropServices;
using System.Text;
using Android.Content;

namespace DotnetDeployer.Fleet.GooAndroid;

/// <summary>Experiment: gives Goo a Vulkan driver that travels inside the app.</summary>
internal static class BundledDriver
{
    public static string? Report { get; private set; }

    public static void Prepare(Context context)
    {
        if (Report is not null)
            return;
        var text = new byte[1024];
        fleet_gpu_prepare(context.ApplicationInfo!.NativeLibraryDir!, "libvulkan_freedreno.so", 1, text, text.Length);
        Report = Encoding.UTF8.GetString(text).TrimEnd('\0');
    }

    [DllImport("gpudriver")]
    private static extern int fleet_gpu_prepare(string libs, string driver, int force, byte[] text, int size);
}
