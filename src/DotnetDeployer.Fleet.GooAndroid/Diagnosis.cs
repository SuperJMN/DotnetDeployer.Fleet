using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using JavaFile = Java.IO.File;

namespace DotnetDeployer.Fleet.GooAndroid;

/// <summary>Finds out why the app cannot open here, or why it closed the last time.</summary>
internal static class Diagnosis
{
    private const int MaxTrace = 6000;
    private const string Seen = "last-exit-seen";

    /// <summary>Goo's minimum, 1.3, the way Android writes Vulkan versions.</summary>
    private const int RequiredVulkan = (1 << 22) | (3 << 12);

    /// <summary>Keeps the next unhandled exception, which Android itself does not remember.</summary>
    public static void RecordCrashes(Context context)
    {
        var file = CrashFile(context);
        AndroidEnvironment.UnhandledExceptionRaiser += (_, args) => Write(file, args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Write(file, args.ExceptionObject);
    }

    /// <summary>What is wrong, or null when there is nothing to tell. A crash is told only once.</summary>
    public static string? Find(Context context)
    {
        var problems = new[] { MissingVulkan(context), LastCrash(context) }.OfType<string>().ToList();
        return problems.Count == 0 ? null : string.Join("\n\n", [.. problems, Describe(context)]);
    }

    private static string? MissingVulkan(Context context) =>
        context.PackageManager!.HasSystemFeature(PackageManager.FeatureVulkanHardwareVersion, RequiredVulkan)
            ? null
            : "This device does not offer Vulkan 1.3, which Goo needs to draw.";

    private static string? LastCrash(Context context)
    {
        var file = CrashFile(context);
        var exception = File.Exists(file) ? File.ReadAllText(file) : null;
        File.Delete(file);

        var manager = (ActivityManager)context.GetSystemService(Context.ActivityService)!;
        var exit = manager.GetHistoricalProcessExitReasons(null, 0, 1).FirstOrDefault();
        var preferences = context.GetSharedPreferences("diagnosis", FileCreationMode.Private)!;
        var isNew = exit is not null && exit.Timestamp > preferences.GetLong(Seen, 0);
        if (isNew)
            preferences.Edit()!.PutLong(Seen, exit!.Timestamp)!.Commit();

        var reason = isNew ? (ApplicationExitInfoReason)exit!.Reason : ApplicationExitInfoReason.Unknown;
        var crashed = reason is ApplicationExitInfoReason.Crash or ApplicationExitInfoReason.CrashNative
            or ApplicationExitInfoReason.InitializationFailure or ApplicationExitInfoReason.Signaled;
        if (exception is null && !crashed)
            return null;

        return string.Join("\n", new[]
        {
            "Fleet closed unexpectedly the last time.",
            isNew ? $"{reason}, status {exit!.Status}: {exit.Description}" : null,
            exception,
            reason == ApplicationExitInfoReason.CrashNative ? NativeTrace(exit!) : null
        }.OfType<string>());
    }

    /// <summary>The readable parts of a native crash report, which Android keeps in a binary format.</summary>
    private static string? NativeTrace(ApplicationExitInfo exit)
    {
        try
        {
            using var stream = exit.TraceInputStream;
            if (stream is null)
                return null;

            using var content = new MemoryStream();
            stream.CopyTo(content);
            var text = new string(content.ToArray().Select(value => value is >= 32 and < 127 ? (char)value : '\n').ToArray());
            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(line => line.Length > 5);
            return Shorten(string.Join("\n", lines));
        }
        catch (Exception error)
        {
            return $"The crash report cannot be read: {error.Message}";
        }
    }

    private static string Describe(Context context)
    {
        var vulkan = context.PackageManager!.GetSystemAvailableFeatures()
            .FirstOrDefault(feature => feature.Name == PackageManager.FeatureVulkanHardwareVersion)?.Version;
        return string.Join("\n",
            $"{Build.Manufacturer} {Build.Model}, Android {Build.VERSION.Release} ({Build.VERSION.SdkInt})",
            $"Vulkan {(vulkan is { } version ? $"{version >> 22}.{(version >> 12) & 0x3ff}.{version & 0xfff}" : "not declared")}",
            $"{string.Join(", ", Build.SupportedAbis ?? [])}, pages of {Android.Systems.Os.Sysconf(Android.Systems.OsConstants.ScPagesize)} bytes");
    }

    private static void Write(string file, object error)
    {
        try
        {
            File.WriteAllText(file, Shorten(error.ToString() ?? ""));
        }
        catch (IOException)
        {
            // The app is closing anyway, and Android still knows that it crashed.
        }
    }

    private static string Shorten(string text) => text.Length <= MaxTrace ? text : text[..MaxTrace] + "…";

    private static string CrashFile(Context context) => new JavaFile(context.FilesDir, "crash.txt").AbsolutePath;
}
