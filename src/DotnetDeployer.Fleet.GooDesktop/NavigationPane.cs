namespace DotnetDeployer.Fleet.GooDesktop;

/// <summary>The sections: a rail at the side or, where the window is narrow, a bar at the bottom.</summary>
internal sealed class NavigationPane(FleetSession session) : Cell
{
    private static readonly (Section Section, SvgSource Icon)[] Sections =
    [
        (Section.Projects, Icons.Projects),
        (Section.Jobs, Icons.Jobs),
        (Section.Workers, Icons.Workers),
        (Section.Secrets, Icons.Secrets),
        (Section.Settings, Icons.Settings)
    ];

    protected override Blob Build()
    {
        var palette = Palette.Current;
        var viewport = Viewport.Of(Host);
        if (viewport.IsCompact)
            return BottomBar();

        var compact = !viewport.HasLabelledRail;

        return new Column
        {
            Width = compact ? Viewport.NarrowRail : Viewport.WideRail,
            Height = Length.Percent(100),
            FlexShrink = 0,
            BackgroundColor = palette.Rail,
            Children =
            [
                new Row
                {
                    Gap = 10,
                    AlignItems = AlignItems.Center,
                    Padding = compact ? new Edges(18, 12, 14, 12) : new Edges(18, 16, 14, 16),
                    Children = Ui.Children(
                        new Image(Brand.Logo) { Width = 40, Height = 40, FlexShrink = 0 },
                        compact ? null : new Column
                        {
                            Children = [Ui.Label("Fleet", 18, weight: 600), Ui.Muted("DotnetDeployer", 12)]
                        })
                },
                // The rocket's band.
                new Container
                {
                    Height = 8,
                    FlexShrink = 0,
                    FlexDirection = FlexDirection.Row,
                    Overflow = Overflow.Hidden,
                    Children = [Brand.Chequer(palette.Launch)]
                },
                new Column
                {
                    Padding = new Edges(16, 10),
                    Gap = 2,
                    Children = [.. Sections.Select(item => Item(item.Section, item.Icon, CountOf(item.Section), compact))]
                },
                Ui.Spacer(),
                Coordinator(compact)
            ]
        };
    }

    private int? CountOf(Section section) => section switch
    {
        Section.Projects => session.Projects.Value?.Count,
        Section.Jobs => session.Jobs.Value?.Count(job => JobStatusDisplay.IsActive(job.Status)),
        _ => null
    };

    /// <summary>The sections within reach of a thumb. A lost connection still shows in the page's banner.</summary>
    private Blob BottomBar()
    {
        var palette = Palette.Current;
        return new Row
        {
            Width = Length.Percent(100),
            FlexShrink = 0,
            Padding = 6,
            Gap = 4,
            BackgroundColor = palette.Rail,
            BorderWidth = new Edges(1, 0, 0, 0),
            BorderColor = palette.Border,
            Children = [.. Sections.Select(item => BottomItem(item.Section, item.Icon))]
        };
    }

    private Blob BottomItem(Section section, SvgSource icon)
    {
        var palette = Palette.Current;
        var selected = session.Route.Value.Section == section;
        var color = selected ? palette.Text : palette.Muted;
        return new Button
        {
            Key = section.ToString(),
            OnClick = () => session.Go(new SectionRoute(section)),
            Accessibility = new Accessibility { Role = AccessibilityRole.Button, Name = section.ToString(), Selected = selected },
            Height = 52,
            FlexGrow = 1,
            FlexShrink = 1,
            FlexBasis = 0,
            MinWidth = 0,
            Gap = 2,
            Padding = 0,
            BorderRadius = 8,
            FlexDirection = FlexDirection.Column,
            AlignItems = AlignItems.Center,
            JustifyContent = JustifyContent.Center,
            BackgroundColor = selected ? palette.Text.WithOpacity(0.1) : Color.Transparent,
            Cursor = Cursor.Pointer,
            HoverStyle = new Style { BackgroundColor = palette.Text.WithOpacity(selected ? 0.13 : 0.06) },
            FocusStyle = Ui.FocusRing(),
            Children = [Ui.Icon(icon, 22, color), Ui.Label(section.ToString(), 12, color, 500)]
        };
    }

    private Blob Item(Section section, SvgSource icon, int? count, bool compact)
    {
        var palette = Palette.Current;
        var selected = session.Route.Value.Section == section;
        var color = selected ? palette.Text : palette.Muted;
        var item = new Button
        {
            Key = section.ToString(),
            OnClick = () => session.Go(new SectionRoute(section)),
            Accessibility = new Accessibility { Role = AccessibilityRole.Button, Name = section.ToString(), Selected = selected },
            Height = 38,
            Gap = 12,
            Padding = new Edges(0, 12),
            BorderRadius = 6,
            FlexDirection = FlexDirection.Row,
            AlignItems = AlignItems.Center,
            BackgroundColor = selected ? palette.Text.WithOpacity(0.1) : Color.Transparent,
            Cursor = Cursor.Pointer,
            HoverStyle = new Style { BackgroundColor = palette.Text.WithOpacity(selected ? 0.13 : 0.06) },
            FocusStyle = Ui.FocusRing(),
            Children = Ui.Children(
                Ui.Icon(icon, 20, color),
                compact ? null : Ui.Label(section.ToString(), 14, color, 500),
                compact ? null : Ui.Spacer(),
                compact || count is null or 0 ? null : Ui.Muted(count.Value.ToString()))
        };

        return compact ? new Tooltip(section.ToString(), item) { Placement = PortalPlacement.Right } : item;
    }

    private Blob Coordinator(bool compact)
    {
        var palette = Palette.Current;
        var health = session.Health.Value;
        var failing = session.ConnectionError.Value is not null;
        var (text, color) = failing ? ("No connection", palette.Danger)
            : health is null ? ("Checking…", palette.Warning)
            : ("Connected", palette.Success);

        if (compact)
        {
            return new Row
            {
                JustifyContent = JustifyContent.Center,
                Padding = 20,
                Children = [new Tooltip($"{text} · {session.Endpoint}", Ui.Dot(color, 10)) { Placement = PortalPlacement.Right }]
            };
        }

        return new Column
        {
            Padding = new Edges(14, 22, 18, 22),
            Gap = 2,
            Children =
            [
                new Row { Gap = 8, AlignItems = AlignItems.Center, Children = [Ui.Dot(color), Ui.Label(text, 13, weight: 500)] },
                Ui.Muted(new Uri(session.Endpoint).Authority, 12)
            ]
        };
    }
}
