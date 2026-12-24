namespace DotnetDeployer.Fleet.GooApp;

/// <summary>The app's only window, ready for whichever platform shows it.</summary>
public static class FleetWindow
{
    /// <param name="hasRemote">Whether it is driven with a remote and an on-screen keyboard, as on a television.</param>
    /// <param name="redrawsWholeWindow">Whether to avoid partial redraws. See <see cref="FullRedraw"/>.</param>
    public static Window Create(bool hasRemote = false, bool redrawsWholeWindow = false)
    {
        var session = new FleetSession(new FileSettingsService(), new FilePackageTargetSelectionStore(), hasRemote);
        var window = new Window
        {
            Title = "DotnetDeployer Fleet",
            Size = new LayoutSize(1240, 800),
            MinSize = new LayoutSize(360, 360),
            Icon = Brand.Logo,
            Theme = FleetTheme.Create(),
            ThemeMode = FleetTheme.ModeOf(session.Theme.Value),
            Root = new Shell(session)
        };
        if (redrawsWholeWindow)
            FullRedraw.Apply(window);
        return window;
    }
}
