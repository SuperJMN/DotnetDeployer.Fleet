using System.Reflection;

namespace DotnetDeployer.Fleet.GooDesktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.Configure(Assembly.GetExecutingAssembly());

        var session = new FleetSession(new FileSettingsService(), new FilePackageTargetSelectionStore());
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

        Application.Run(window);
    }
}
