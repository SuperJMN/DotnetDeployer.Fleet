using System.Runtime.InteropServices;
using Android.Content;
using Android.Content.PM;

namespace DotnetDeployer.Fleet.GooAndroid;

/// <summary>
/// Gives Goo a newer Vulkan driver on phones whose Adreno GPU comes with one older than 1.3, where it
/// would draw with the CPU. The driver, Mesa's Turnip, works only inside this app; see native/README.md.
/// Everywhere else this does nothing.
/// </summary>
internal static class BundledDriver
{
    private const int MaxFailedStarts = 2;
    private const string FailedStarts = "failed-starts";
    private const string Installed = "installed";

    /// <summary>1.3, the way Android writes Vulkan versions.</summary>
    private const int RequiredVulkan = (1 << 22) | (3 << 12);

    private static bool isPrepared;
    private static bool isTrying;

    /// <summary>Must be called before Goo opens a window, which is when it asks for Vulkan.</summary>
    public static void Prepare(Context context)
    {
        if (isPrepared || !IsNeeded(context))
            return;

        isPrepared = true;
        var starts = Starts(context);
        var installed = context.PackageManager!.GetPackageInfo(context.PackageName!, PackageInfoFlags.MetaData)!.LastUpdateTime;
        var failed = starts.GetLong(Installed, 0) == installed ? starts.GetInt(FailedStarts, 0) : 0;
        if (failed >= MaxFailedStarts)
            return;

        // Counts as failed until something is drawn. A driver that closes the app must not close it forever.
        isTrying = true;
        starts.Edit()!.PutLong(Installed, installed)!.PutInt(FailedStarts, failed + 1)!.Commit();
        fleet_use_bundled_driver(context.ApplicationInfo!.NativeLibraryDir!);
    }

    /// <summary>Tells that the app got to draw.</summary>
    public static void Worked(Context context)
    {
        if (isTrying)
            Starts(context).Edit()!.PutInt(FailedStarts, 0)!.Apply();
    }

    private static ISharedPreferences Starts(Context context) =>
        context.GetSharedPreferences("bundled-driver", FileCreationMode.Private)!;

    private static bool IsNeeded(Context context) =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64
        && !context.PackageManager!.HasSystemFeature(PackageManager.FeatureVulkanHardwareVersion, RequiredVulkan);

    [DllImport("fleetgpu")]
    private static extern int fleet_use_bundled_driver(string libraries);
}
