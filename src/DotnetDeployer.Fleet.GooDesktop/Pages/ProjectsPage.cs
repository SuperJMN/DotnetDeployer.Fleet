namespace DotnetDeployer.Fleet.GooDesktop.Pages;

internal sealed class ProjectsPage(FleetSession session) : Cell
{
    private string search = "";

    protected override void Mounted() => Every(TimeSpan.FromSeconds(1), () =>
    {
        if (InFlight().Count > 0) Rebuild();
    });

    protected override Blob Build()
    {
        var projects = session.Projects.Value;
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header("Projects", projects is null ? null : Summary(projects), null,
                    Ui.IconButton(Icons.Refresh, "Refresh", () => _ = session.Refresh()),
                    Ui.Button("Add Project", () => session.EditProject(null), Icons.Plus, primary: true)),
                projects switch
                {
                    null => Ui.Loading("Loading projects…"),
                    { Count: 0 } => Ui.Empty("No projects yet", "Add the Git repository of a .NET solution to build and deploy it from Fleet.",
                        Ui.Button("Add Project", () => session.EditProject(null), Icons.Plus, primary: true)),
                    _ => Content(projects)
                }
            ]
        };
    }

    private Blob Content(IReadOnlyList<Project> projects)
    {
        var jobs = (session.Jobs.Value ?? []).ToLookup(job => job.ProjectId);
        var visible = Sort(projects.Where(Matches), jobs).ToList();
        var inFlight = InFlight();

        return Ui.Scroll(
            inFlight.Count == 0 ? null : InFlightPanel(inFlight),
            new Row
            {
                Gap = 12,
                FlexShrink = 0,
                Children =
                [
                    new Container
                    {
                        FlexGrow = 1,
                        Children =
                        [
                            new TextField(search, value => search = value, "Search by name or repository")
                            {
                                AccessibilityName = "Search projects",
                                Clearable = true,
                                Leading = Ui.Icon(Icons.Search, 17, Palette.Current.Muted)
                            }
                        ]
                    },
                    new Container
                    {
                        Width = 180,
                        FlexShrink = 0,
                        Children =
                        [
                            new ComboBox
                            {
                                Items = ProjectSortOption.All.Select(option => new SelectionItem(option.Order.ToString(), option.Label)).ToList(),
                                SelectedId = session.ProjectSort.Value.ToString(),
                                OnSelect = id => session.SetProjectSort(Enum.Parse<ProjectSortOrder>(id)),
                                AccessibilityName = "Sort projects by"
                            }
                        ]
                    }
                ]
            },
            visible.Count == 0
                ? Ui.Empty("No matching projects", "No project name or repository contains the search text.")
                : Ui.Panel([.. visible.SelectMany((project, index) => index == 0
                    ? new[] { ProjectRow(project, jobs[project.Id].ToList()) }
                    : [Ui.Divider(), ProjectRow(project, jobs[project.Id].ToList())])]));
    }

    private Blob InFlightPanel(IReadOnlyList<DeploymentJob> jobs) => Ui.Panel(
        [.. jobs.Select(job => (Blob)new Button
        {
            Key = job.Id.ToString(),
            OnClick = () => session.Go(new JobRoute(job.Id, new SectionRoute(Section.Projects))),
            FlexDirection = FlexDirection.Column,
            AlignItems = AlignItems.Stretch,
            Gap = 10,
            Padding = new Edges(14, 18),
            BackgroundColor = Color.Transparent,
            Cursor = Cursor.Pointer,
            HoverStyle = new Style { BackgroundColor = Palette.Current.Text.WithOpacity(0.04) },
            FocusStyle = Ui.FocusRing(),
            Children =
            [
                new Row
                {
                    Gap = 12,
                    AlignItems = AlignItems.Center,
                    Children = Ui.Children(
                        Ui.Label(session.ProjectName(job.ProjectId), 15, weight: 600),
                        Ui.Code(JobNaming.Name(job)),
                        Ui.Status(job),
                        Ui.Spacer(),
                        job.CurrentPhase is null ? null : Ui.Muted(PhaseNameFormatter.Format(job.CurrentPhase)),
                        Ui.Code(JobDurationFormatter.Format(job.GetElapsedDurationMs(DateTimeOffset.UtcNow))))
                },
                FlightProgress.Bar(job)
            ]
        })]);

    private Blob ProjectRow(Project project, IReadOnlyList<DeploymentJob> jobs)
    {
        var palette = Palette.Current;
        return new Row
        {
            Key = project.Id.ToString(),
            FlexShrink = 0,
            AlignItems = AlignItems.Center,
            HoverStyle = new Style { BackgroundColor = palette.Text.WithOpacity(0.04) },
            Children =
            [
                new Button
                {
                    OnClick = () => session.Go(new ProjectRoute(project.Id)),
                    AccessibilityName = $"Open {project.Name}",
                    FlexGrow = 1,
                    FlexShrink = 1,
                    FlexBasis = 0,
                    MinWidth = 0,
                    FlexDirection = FlexDirection.Row,
                    AlignItems = AlignItems.Center,
                    Gap = 16,
                    Padding = new Edges(12, 8, 12, 18),
                    BackgroundColor = Color.Transparent,
                    Cursor = Cursor.Pointer,
                    FocusStyle = Ui.FocusRing(),
                    Children =
                    [
                        Ui.ProjectIcon(session, project.Id),
                        new Column
                        {
                            FlexGrow = 1,
                            FlexShrink = 1,
                            FlexBasis = 0,
                            MinWidth = 0,
                            Children = [Ui.Label(project.Name, 15, weight: 600), Ui.Muted(RepositoryOf(project))]
                        },
                        RunHistory.Compact(jobs),
                        LastDeploy(project)
                    ]
                },
                Ui.IconButton(Icons.Rocket, $"Queue deploy of {project.Name}", () => session.ConfirmDeploy(project)),
                new Container { Margin = new Edges(0, 12, 0, 2), Children = [ProjectMenu.For(session, project)] }
            ]
        };
    }

    private static Blob LastDeploy(Project project)
    {
        if (project.LastDeployStatus is not { } status || project.LastDeployFinishedAt is not { } finishedAt)
            return new Container { Width = 220, FlexShrink = 0, Children = [Ui.Muted("Never deployed")] };

        var name = VersionDisplay.Visible(project.LastDeployVersion) is { Length: > 0 } version
            ? version
            : JobNaming.ShortSha(project.LastDeployCommitSha);
        return new Column
        {
            Width = 220,
            FlexShrink = 0,
            Gap = 1,
            Children =
            [
                Ui.Status(status, project.LastDeployNuGetVerification),
                new Row
                {
                    Gap = 8,
                    Children = Ui.Children(
                        name is null ? null : Ui.Code(name, 12),
                        Ui.Muted(RelativeTimeFormatter.Format(finishedAt, DateTimeOffset.UtcNow), 12))
                }
            ]
        };
    }

    private IReadOnlyList<DeploymentJob> InFlight() =>
        (session.Jobs.Value ?? []).Where(job => JobStatusDisplay.IsActive(job.Status)).ToList();

    private bool Matches(Project project) =>
        string.IsNullOrWhiteSpace(search)
        || project.Name.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase)
        || project.GitUrl.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase);

    private IEnumerable<Project> Sort(IEnumerable<Project> projects, ILookup<Guid, DeploymentJob> jobs)
    {
        var byName = projects.OrderBy(project => project.Name, StringComparer.CurrentCultureIgnoreCase);
        return session.ProjectSort.Value switch
        {
            ProjectSortOrder.LastDeploy => byName.OrderByDescending(project => project.LastDeployFinishedAt ?? DateTimeOffset.MinValue),
            ProjectSortOrder.RecentActivity => byName.OrderByDescending(RecentActivity),
            _ => byName
        };

        DateTimeOffset RecentActivity(Project project) => jobs[project.Id]
            .Where(job => JobStatusDisplay.IsActive(job.Status))
            .Select(job => job.EnqueuedAt)
            .Append(project.LastActivityAt ?? DateTimeOffset.MinValue)
            .Max();
    }

    private string Summary(IReadOnlyList<Project> projects)
    {
        var failing = projects.Count(project => project.LastDeployStatus == JobStatus.Failed);
        var total = projects.Count == 1 ? "1 project" : $"{projects.Count} projects";
        return failing == 0 ? total : $"{total} · {failing} with a failed last deploy";
    }

    private static string RepositoryOf(Project project)
    {
        var url = project.GitUrl;
        var start = url.IndexOf("://", StringComparison.Ordinal);
        return $"{(start < 0 ? url : url[(start + 3)..])} @ {project.Branch}";
    }
}
