namespace DotnetDeployer.Fleet.GooApp.Pages;

internal sealed class JobsPage(FleetSession session) : Cell
{
    private readonly ElementHandle jobList = new();
    private string search = "";

    protected override void Mounted()
    {
        JobList.RevealReturnedFrom(session, jobList);
        Every(TimeSpan.FromSeconds(1), () =>
        {
            if (session.Jobs.Value?.Any(job => JobStatusDisplay.IsActive(job.Status)) == true) Rebuild();
        });
    }

    protected override Blob Build()
    {
        var viewport = Viewport.Of(Host);
        var jobs = session.Jobs.Value;
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header(viewport, "Jobs", "Builds and deploys of all projects, newest first", null,
                    Ui.IconButton(Icons.Refresh, "Refresh", () => _ = session.Refresh()),
                    Ui.Button("Clear Jobs", () => session.ConfirmClearJobs(null), Icons.Sweep)),
                jobs switch
                {
                    null => Ui.Loading("Loading jobs…"),
                    { Count: 0 } => Ui.Empty("No jobs yet", "Queue a deploy or a build from a project and it will show up here."),
                    _ => Content(viewport, jobs)
                }
            ]
        };
    }

    private Blob Content(Viewport viewport, IReadOnlyList<DeploymentJob> jobs)
    {
        var visible = jobs.Where(Matches).ToList();
        return new Column
        {
            FlexGrow = 1,
            FlexShrink = 1,
            FlexBasis = 0,
            MinHeight = 0,
            Padding = Ui.PagePadding(viewport),
            Gap = 16,
            Children =
            [
                session.Typing.Field(new TextField(search, value => search = value, "Search by project, version or status")
                {
                    AccessibilityName = "Search jobs",
                    Clearable = true,
                    Leading = Ui.Icon(Icons.Search, 17, Palette.Current.Muted)
                }),
                visible.Count == 0
                    ? Ui.Empty("No matching jobs", "No project, version or status contains the search text.")
                    : JobList.Of(session, viewport, visible, showProject: true, new SectionRoute(Section.Jobs), jobList)
            ]
        };
    }

    private bool Matches(DeploymentJob job)
    {
        var text = search.Trim();
        return text.Length == 0
               || Contains(session.ProjectName(job.ProjectId))
               || Contains(JobNaming.Name(job))
               || Contains(JobStatusDisplay.Text(job.Status, job.NuGetVerification));

        bool Contains(string value) => value.Contains(text, StringComparison.CurrentCultureIgnoreCase);
    }
}
