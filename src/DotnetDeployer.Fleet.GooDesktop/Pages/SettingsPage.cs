using System.Reflection;

namespace DotnetDeployer.Fleet.GooDesktop.Pages;

internal sealed class SettingsPage(FleetSession session) : Cell
{
    protected override Blob Build()
    {
        var viewport = Viewport.Of(Host);
        var failing = session.ConnectionError.Value;
        var palette = Palette.Current;
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header(viewport, "Settings", null, null),
                Ui.Scroll(viewport,
                    Group("Appearance",
                        Setting("Theme", new ToggleGroup(
                            Enum.GetNames<AppTheme>().Select(name => new ToggleOption(name, name)).ToList(),
                            session.Theme.Value.ToString(),
                            id => session.SetTheme(Enum.Parse<AppTheme>(id))))),
                    Group("Coordinator",
                        Setting("Endpoint", Selectable(session.Endpoint)),
                        Setting("Status", new Row
                        {
                            Gap = 8,
                            AlignItems = AlignItems.Center,
                            MinWidth = 0,
                            FlexShrink = 1,
                            Children =
                            [
                                Ui.Dot(failing is null ? palette.Success : palette.Danger),
                                Ui.Label(failing ?? "Connected", wrap: true)
                            ]
                        }),
                        Setting("Version", Selectable(VersionDisplay.Visible(session.Health.Value?.Version) ?? "Unknown"))),
                    Group("This app",
                        Setting("Version", Selectable(VersionDisplay.Visible(AppVersion) ?? "Unknown")),
                        Setting("Drawn with", Selectable($"Goo {VersionDisplay.Visible(VersionOf(typeof(Window).Assembly))} on {Host.RenderingDevice.Name}"))),
                    Group("Session",
                        Setting($"Signed in as {session.Credentials?.Username}", Ui.Button("Sign out", session.SignOut))))
            ]
        };
    }

    private static string? AppVersion => VersionOf(Assembly.GetExecutingAssembly());

    private static string? VersionOf(Assembly assembly) =>
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

    private static Blob Selectable(string text)
    {
        var label = Ui.Label(text, wrap: true);
        label.Selectable = true;
        return label;
    }

    private static Blob Group(string title, params Blob[] settings)
    {
        var panel = Ui.Panel([Ui.Title(title), .. settings]);
        panel.Padding = 20;
        panel.Gap = 14;
        panel.MaxWidth = 720;
        return panel;
    }

    private static Blob Setting(string name, Blob value)
    {
        var label = Ui.Muted(name, 14);
        label.FlexShrink = 0;
        return new Row
        {
            Gap = 24,
            AlignItems = AlignItems.Center,
            JustifyContent = JustifyContent.SpaceBetween,
            Children = [label, value]
        };
    }
}
