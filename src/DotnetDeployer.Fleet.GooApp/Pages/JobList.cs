namespace DotnetDeployer.Fleet.GooApp.Pages;

/// <summary>Jobs as rows that open them. The project column shows only where projects are mixed.</summary>
internal static class JobList
{

    public static Blob Of(FleetSession session, Viewport viewport, IReadOnlyList<DeploymentJob> jobs, bool showProject, Route from, ElementHandle handle)
    {
        var stacked = viewport.ContentWidth < (showProject ? 860 : 700);
        var rowHeight = stacked ? 62 : 54;
        return new VirtualRows<DeploymentJob>(jobs, rowHeight, job => job.Id.ToString(), job => Row(session, job, showProject, from, stacked, rowHeight))
        {
            // A list keeps the row height it was created with.
            Handle = handle,
            Key = stacked ? "stacked-jobs" : "jobs",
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
    }

    /// <summary>Scrolls to the job the user comes back from, whose row may be out of sight.</summary>
    public static void RevealReturnedFrom(FleetSession session, ElementHandle handle)
    {
        if (session.ReturnedFrom is { } jobId)
            handle.ScrollToItem(jobId.ToString(), ScrollAlignment.Center, settle: false);
    }

    private static Blob Row(FleetSession session, DeploymentJob job, bool showProject, Route from, bool stacked, double height)
    {
        var palette = Palette.Current;
        return new Button
        {
            OnClick = () => session.Go(new JobRoute(job.Id, from)),
            AutoFocus = session.ReturnedFrom == job.Id,
            AccessibilityName = $"Open {JobNaming.Title(job)}",
            Width = Length.Percent(100),
            Height = height,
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
            Children = stacked ? StackedCells(session, job, showProject) : Cells(session, job, showProject)
        };
    }

    private static List<Blob> Cells(FleetSession session, DeploymentJob job, bool showProject) => Ui.Children(
        showProject ? Ui.ProjectIcon(session, job.ProjectId, 28) : null,
        showProject ? Grow(Ui.Label(session.ProjectName(job.ProjectId), 14, weight: 600)) : null,
        Grow(Ui.Code(JobNaming.Name(job))),
        Fixed(80, Ui.Muted(job.Kind == JobKind.PackageBuild ? "Packages" : "Deploy")),
        Fixed(210, Ui.Status(job)),
        Fixed(130, Ui.Muted(RelativeTimeFormatter.Format(job.FinishedAt ?? job.EnqueuedAt, DateTimeOffset.UtcNow))),
        Fixed(64, Ui.Code(JobDurationFormatter.Format(job.GetElapsedDurationMs(DateTimeOffset.UtcNow)))));

    /// <summary>The same facts in two lines, for a list too narrow for its columns.</summary>
    private static List<Blob> StackedCells(FleetSession session, DeploymentJob job, bool showProject)
    {
        var now = DateTimeOffset.UtcNow;
        var name = Ui.Code(JobNaming.Name(job), showProject ? 12 : 14);
        var kind = job.Kind == JobKind.PackageBuild ? "Packages" : "Deploy";
        var when = RelativeTimeFormatter.Format(job.FinishedAt ?? job.EnqueuedAt, now);
        return Ui.Children(
            showProject ? Ui.ProjectIcon(session, job.ProjectId, 32) : null,
            new Column
            {
                FlexGrow = 1,
                FlexShrink = 1,
                FlexBasis = 0,
                MinWidth = 0,
                Gap = 2,
                Children =
                [
                    new Row
                    {
                        Gap = 12,
                        AlignItems = AlignItems.Center,
                        Children = [Grow(showProject ? Ui.Label(session.ProjectName(job.ProjectId), 14, weight: 600) : name), Ui.Status(job)]
                    },
                    new Row
                    {
                        Gap = 12,
                        AlignItems = AlignItems.Center,
                        Children = Ui.Children(
                            showProject ? Grow(name) : Grow(Ui.Muted(kind, 12)),
                            Ui.Muted(when, 12),
                            Ui.Code(JobDurationFormatter.Format(job.GetElapsedDurationMs(now)), 12))
                    }
                ]
            });
    }

    private static Blob Grow(Blob content) => new Row { FlexGrow = 1, FlexShrink = 1, FlexBasis = 0, MinWidth = 0, Children = [content] };

    private static Blob Fixed(double width, Blob content) => new Row { Width = width, FlexShrink = 0, Children = [content] };
}
