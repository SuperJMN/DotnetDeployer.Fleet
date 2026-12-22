namespace DotnetDeployer.Fleet.GooDesktop.Session;

/// <summary>A package that can be built. <see cref="Key"/> is how DotnetDeployer names it.</summary>
internal sealed record PackageTarget(string Label, string Format, string Architecture)
{
    public string Key => $"{Format}:{Architecture}";
}

internal sealed record PackagePlatform(string Name, IReadOnlyList<PackageTarget> Targets);

/// <summary>The packages Fleet offers, the same as the Avalonia app.</summary>
internal static class PackageCatalog
{
    public const string DefaultTarget = "exe-setup:x64";

    public static IReadOnlyList<PackagePlatform> Platforms { get; } =
    [
        new("Windows",
        [
            new("Setup (.exe) x64", "exe-setup", "x64"),
            new("Setup (.exe) x86", "exe-setup", "x86"),
            new("Self-extracting x64", "exe-sfx", "x64"),
            new("Self-extracting x86", "exe-sfx", "x86"),
            new("MSIX x64", "msix", "x64"),
            new("MSIX x86", "msix", "x86")
        ]),
        new("Linux",
        [
            new("DEB x64", "deb", "x64"),
            new("DEB ARM64", "deb", "arm64"),
            new("RPM x64", "rpm", "x64"),
            new("RPM ARM64", "rpm", "arm64"),
            new("AppImage x64", "appimage", "x64"),
            new("Flatpak x64", "flatpak", "x64")
        ]),
        new("macOS",
        [
            new("DMG x64", "dmg", "x64"),
            new("DMG ARM64", "dmg", "arm64")
        ]),
        // Android ignores the architecture, but the coordinator always expects one.
        new("Android",
        [
            new("APK", "apk", "x64"),
            new("AAB", "aab", "x64")
        ])
    ];

    /// <summary>The remembered targets that still exist or, when none does, the default one.</summary>
    public static IReadOnlySet<string> Restore(IEnumerable<string> remembered)
    {
        var known = Platforms.SelectMany(platform => platform.Targets).Select(target => target.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        known.IntersectWith(remembered);
        return known.Count > 0 ? known : new HashSet<string> { DefaultTarget };
    }

    public static List<PackageBuildTarget> ToRequest(IReadOnlySet<string> selected) =>
        Platforms.SelectMany(platform => platform.Targets)
            .Where(target => selected.Contains(target.Key))
            .Select(target => new PackageBuildTarget { Format = target.Format, Architecture = target.Architecture })
            .ToList();
}
