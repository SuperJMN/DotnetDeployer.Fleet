namespace DotnetDeployer.Fleet.GooDesktop.Pages;

/// <summary>Jobs as rows that open them. The project column shows only where projects are mixed.</summary>
internal static class JobList
{
    private const double RowHeight = 54;

    public static Blob Of(FleetSession session, IReadOnlyList<DeploymentJob> jobs, bool showProject, Route from) =>
        new VirtualRows<DeploymentJob>(jobs, RowHeight, job => job.Id.ToString(), job => Row(session, job, showProject, from))
        {
            Style = new Style
            {
                FlexGrow = 1,
                FlexShrink = 1,
                FlexBasis = 0,
                MinHeight = 0,
                BackgroundColor = Palette.Current.Panel,
                BorderColor = Palette.Current.Border,
                BorderWidth = 1,
                BorderRadius = 8
            }
        };

    private static Blob Row(FleetSession session, DeploymentJob job, bool showProject, Route from)
    {
        var palette = Palette.Current;
        return new Button
        {
            OnClick = () => session.Go(new JobRoute(job.Id, from)),
            AccessibilityName = $"Open {JobNaming.Title(job)}",
            Width = Length.Percent(100),
            Height = RowHeight,
            Gap = 16,
            Padding = new Edges(0, 18),
            FlexDirection = FlexDirection.Row,
            AlignItems = AlignItems.Center,
            BorderWidth = new Edges(0, 0, 1, 0),
            BorderColor = palette.Border,
            BackgroundColor = Color.Transparent,
            Cursor = Cursor.Pointer,
            HoverStyle = new Style { BackgroundColor = palette.Text.WithOpacity(0.04) },
            FocusStyle = new Style { BackgroundColor = palette.Accent.WithOpacity(0.18) },
            Children = Ui.Children(
                showProject ? Ui.ProjectIcon(session, job.ProjectId, 28) : null,
                showProject ? Grow(Ui.Label(session.ProjectName(job.ProjectId), 14, weight: 600)) : null,
                Grow(Ui.Code(JobNaming.Name(job))),
                Fixed(80, Ui.Muted(job.Kind == JobKind.PackageBuild ? "Packages" : "Deploy")),
                Fixed(210, Ui.Status(job)),
                Fixed(130, Ui.Muted(RelativeTimeFormatter.Format(job.FinishedAt ?? job.EnqueuedAt, DateTimeOffset.UtcNow))),
                Fixed(64, Ui.Code(JobDurationFormatter.Format(job.GetElapsedDurationMs(DateTimeOffset.UtcNow)))))
        };
    }

    private static Blob Grow(Blob content) => new Row { FlexGrow = 1, FlexShrink = 1, FlexBasis = 0, MinWidth = 0, Children = [content] };

    private static Blob Fixed(double width, Blob content) => new Row { Width = width, FlexShrink = 0, Children = [content] };
}
