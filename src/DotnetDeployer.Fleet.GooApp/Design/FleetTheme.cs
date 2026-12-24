namespace DotnetDeployer.Fleet.GooApp.Design;

internal static class FleetTheme
{
    public const string Sans = "IBM Plex Sans";
    public const string Mono = "IBM Plex Mono";

    public static Theme Create()
    {
        var theme = Build(Palette.Light);
        theme.Dark = Build(Palette.Dark);
        theme.Fonts =
        [
            Font(Sans, "IBMPlexSans-Regular.ttf", 400),
            Font(Sans, "IBMPlexSans-Medium.ttf", 500),
            Font(Sans, "IBMPlexSans-SemiBold.ttf", 600),
            Font(Mono, "IBMPlexMono-Regular.ttf", 400)
        ];
        return theme;
    }

    public static ThemeMode ModeOf(AppTheme theme) => theme switch
    {
        AppTheme.Light => ThemeMode.Light,
        AppTheme.Dark => ThemeMode.Dark,
        _ => ThemeMode.System
    };

    private static Theme Build(Palette palette)
    {
        var theme = palette.ApplyTo(new Theme { FontFamily = Sans, FontSize = 14, Color = palette.Text });
        return theme
            .SetMetric("control-radius", 5)
            .SetMetric("panel-radius", 8)
            .SetMetric("font-size", 14);
    }

    private static FontSource Font(string family, string file, int weight) =>
        FontSource.FromMemory(family, Goo.Assets.ReadAllBytes($"Assets/Fonts/{file}", typeof(FleetTheme).Assembly), weight);
}
