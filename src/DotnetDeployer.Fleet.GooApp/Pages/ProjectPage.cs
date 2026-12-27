namespace DotnetDeployer.Fleet.GooApp.Pages;

internal sealed class ProjectPage(FleetSession session, Guid projectId) : Cell
{
    private const string JobsTab = "jobs";
    private const string SecretsTab = "secrets";

    private readonly ElementHandle jobList = new();
    private string tab = JobsTab;

    protected override void Mounted()
    {
        JobList.RevealReturnedFrom(session, jobList);
        Every(TimeSpan.FromSeconds(1), () =>
        {
            if (Jobs().Any(job => JobStatusDisplay.IsActive(job.Status))) Rebuild();
        });
    }

    protected override Blob Build()
    {
        if (session.FindProject(projectId) is not { } project)
        {
            return session.Projects.Value is null
                ? Ui.Loading("Loading project…")
                : Ui.Empty("This project no longer exists", "It was deleted from the coordinator.", Ui.Button("Back to projects", session.GoBack));
        }

        var viewport = Viewport.Of(Host);
        var jobs = Jobs();
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header(viewport, project.Name, $"{project.GitUrl} @ {project.Branch} · {Polling(project)}", Ui.BackButton(session),
                    Ui.Button("Queue Build", () => session.QueueBuild(project), Icons.Package),
                    Ui.LaunchButton("Queue Deploy", () => session.ConfirmDeploy(project)),
                    ProjectMenu.For(session, project)),
                new Column
                {
                    FlexGrow = 1,
                    FlexShrink = 1,
                    FlexBasis = 0,
                    MinHeight = 0,
                    Gap = 16,
                    Padding = Ui.PagePadding(viewport),
                    Children = Ui.Children(
                    [
                        new Row
                        {
                            AlignItems = AlignItems.Center,
                            FlexShrink = 0,
                            Children = Ui.Children(
                                new TabBar([new NavigationItem { Id = JobsTab, Label = "Jobs" }, new NavigationItem { Id = SecretsTab, Label = "Secrets" }], tab, id => tab = id),
                                Ui.Spacer(),
                                tab == JobsTab ? Ui.Button("Clear Jobs", () => session.ConfirmClearJobs(project), Icons.Sweep) : null)
                        },
                        .. tab == SecretsTab ? SecretsContent() : JobsContent(viewport, jobs)
                    ])
                }
            ]
        };
    }

    private Blob?[] SecretsContent() => [Mount(() => new SecretsEditor(session, projectId), "secrets")];

    private Blob?[] JobsContent(Viewport viewport, IReadOnlyList<DeploymentJob> jobs)
    {
        if (jobs.Count == 0)
            return [Ui.Empty("No builds or deployments yet", "Use Queue Deploy or Queue Build above to enqueue the first run.")];

        var from = new ProjectRoute(projectId);
        var history = Ui.Panel(
            RunHistory.Large(jobs, viewport.ContentWidth - 38, job => session.Go(new JobRoute(job.Id, from))),
            Ui.Muted("Latest jobs, oldest first. Taller bars took longer.", 12));
        history.Padding = 18;
        history.Gap = 10;
        return [viewport.IsTiny ? null : history, JobList.Of(session, viewport, jobs, showProject: false, from, jobList)];
    }

    private IReadOnlyList<DeploymentJob> Jobs() =>
        (session.Jobs.Value ?? []).Where(job => job.ProjectId == projectId).ToList();

    private static string Polling(Project project) => project.PollingIntervalMinutes > 0
        ? $"polled every {project.PollingIntervalMinutes} min"
        : "deployed by hand";
}
