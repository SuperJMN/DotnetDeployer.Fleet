namespace DotnetDeployer.Fleet.GooApp;

/// <summary>The window's root: navigation, the current page and whatever is shown on top of it.</summary>
internal sealed class Shell(FleetSession session) : Cell
{
    protected override void Mounted()
    {
        session.FileDialogOwner = Host;
        Run(_ => session.Start());
        Every(FleetSession.RefreshPeriod, () => _ = session.Refresh());
    }

    protected override Blob Build()
    {
        Host.ThemeMode = FleetTheme.ModeOf(session.Theme.Value);

        return new Container
        {
            Width = Length.Percent(100),
            Height = Length.Percent(100),
            // Only the direction changes, so a page keeps its state when the window is resized.
            FlexDirection = Viewport.Of(Host).IsCompact ? FlexDirection.ColumnReverse : FlexDirection.Row,
            Padding = Insets(),
            BackgroundColor = Palette.Current.Canvas,
            Children = Ui.Children(
            [
                .. session.SignIn.Value switch
                {
                    SignInState.SignedIn => new[] { Mount(() => new NavigationPane(session), "navigation"), CurrentPage() },
                    SignInState.SignedOut => [Mount(() => new SignInPage(session), "sign-in")],
                    _ => [Centered(Ui.Loading($"Connecting to {session.Endpoint}"))]
                },
                session.Dialog.Value?.Invoke(),
                new ToastHost(session.Toasts.Value, session.Dismiss)
            ])
        };
    }

    /// <summary>What a phone's bars, cutout and on-screen keyboard cover.</summary>
    private Edges Insets()
    {
        var safe = Host.SafeAreaInsets;
        return new Edges(safe.Top, safe.Right, safe.Bottom.Magnitude > Host.KeyboardInsets.Bottom.Magnitude ? safe.Bottom : Host.KeyboardInsets.Bottom, safe.Left);
    }

    private Blob CurrentPage() => new Column
    {
        FlexGrow = 1,
        FlexShrink = 1,
        FlexBasis = 0,
        MinWidth = 0,
        MinHeight = 0,
        Children = Ui.Children(ConnectionBanner(), Page())
    };

    private Blob Page() => session.Route.Value switch
    {
        ProjectRoute route => Mount(() => new ProjectPage(session, route.ProjectId), $"project-{route.ProjectId}"),
        JobRoute route => Mount(() => new JobPage(session, route), $"job-{route.JobId}"),
        SectionRoute { Section: Section.Jobs } => Mount(() => new JobsPage(session), "jobs"),
        SectionRoute { Section: Section.Workers } => Mount(() => new WorkersPage(session), "workers"),
        SectionRoute { Section: Section.Secrets } => Mount(() => new SecretsPage(session), "secrets"),
        SectionRoute { Section: Section.Settings } => Mount(() => new SettingsPage(session), "settings"),
        _ => Mount(() => new ProjectsPage(session), "projects")
    };

    private Blob? ConnectionBanner()
    {
        if (session.ConnectionError.Value is not { } error)
            return null;

        var palette = Palette.Current;
        return new Row
        {
            Gap = 10,
            FlexShrink = 0,
            AlignItems = AlignItems.Center,
            Padding = new Edges(10, 28),
            BackgroundColor = palette.Danger.WithOpacity(0.14),
            Children =
            [
                Ui.Icon(Icons.Alert, 18, palette.Danger),
                Ui.Label($"Cannot read from the coordinator. Showing the last known data. {error}", 13, wrap: true)
            ]
        };
    }

    private static Blob Centered(Blob content) => new Column
    {
        Width = Length.Percent(100),
        Height = Length.Percent(100),
        JustifyContent = JustifyContent.Center,
        AlignItems = AlignItems.Center,
        Children = [content]
    };
}
