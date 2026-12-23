namespace DotnetDeployer.Fleet.GooApp;

/// <summary>The app's only window, ready for whichever platform shows it.</summary>
public static class FleetWindow
{
    public static Window Create()
    {
        var session = new FleetSession(new FileSettingsService(), new FilePackageTargetSelectionStore());
        return new Window
        {
            Title = "DotnetDeployer Fleet",
            Size = new LayoutSize(1240, 800),
            MinSize = new LayoutSize(360, 360),
            Icon = Brand.Logo,
            Theme = FleetTheme.Create(),
            ThemeMode = FleetTheme.ModeOf(session.Theme.Value),
            Root = new Shell(session)
        };
    }
}
