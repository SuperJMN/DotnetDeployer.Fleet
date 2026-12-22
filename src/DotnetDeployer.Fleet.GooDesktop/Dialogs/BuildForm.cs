namespace DotnetDeployer.Fleet.GooDesktop.Dialogs;

/// <summary>Chooses which packages to build. The choice is remembered for each project.</summary>
internal sealed class BuildForm : Cell
{
    private readonly FleetSession session;
    private readonly Project project;
    private readonly HashSet<string> selected;
    private IReadOnlyList<string> packageProjects = [];
    private string packageProject = "";
    private string? error;
    private bool isBusy;

    public BuildForm(FleetSession session, Project project)
    {
        this.session = session;
        this.project = project;
        selected = [.. PackageCatalog.Restore(session.PackageTargets.Get(project.Id).GetValueOrDefault([]))];
    }

    protected override void Mounted() => Run(async _ =>
    {
        // Only a help: without it the coordinator picks the project from deployer.yaml.
        var found = await Result.Try(() => session.Client.GetPackageProjectsAsync(project.Id));
        packageProjects = found.IsSuccess ? found.Value : [];
        if (packageProjects.Count == 1)
            packageProject = packageProjects[0];
    });

    protected override Blob Build() => new Dialog
    {
        Open = true,
        Preset = DialogPreset.Form,
        Title = $"Queue build of {project.Name}",
        ConfirmText = selected.Count == 1 ? "Queue 1 package" : $"Queue {selected.Count} packages",
        ConfirmDisabled = isBusy || selected.Count == 0 || (packageProjects.Count > 1 && packageProject.Length == 0),
        Style = Ui.DialogWidth(620),
        OnCancel = session.CloseDialog,
        OnConfirm = Queue,
        Content = new Column
        {
            Gap = 20,
            Children = Ui.Children(
                packageProjects.Count < 2 ? null : new ComboBox
                {
                    Label = "Package project",
                    Placeholder = "Choose a project from deployer.yaml",
                    Items = packageProjects.Select(path => new SelectionItem(path, path)).ToList(),
                    SelectedId = packageProject.Length == 0 ? null : packageProject,
                    OnSelect = path => packageProject = path
                },
                new Row
                {
                    Gap = 24,
                    RowGap = 20,
                    FlexWrap = FlexWrap.Wrap,
                    Children = [.. PackageCatalog.Platforms.Select(Platform)]
                },
                error is null ? null : Ui.ErrorText(error))
        }
    };

    private Blob Platform(PackagePlatform platform) => new Column
    {
        Key = platform.Name,
        Width = 250,
        Gap = 8,
        Children =
        [
            Ui.Label(platform.Name, weight: 600),
            .. platform.Targets.Select(target => (Blob)new Checkbox(selected.Contains(target.Key), isOn => Toggle(target.Key, isOn), target.Label) { Key = target.Key })
        ]
    };

    private void Toggle(string key, bool isOn)
    {
        if (isOn)
            selected.Add(key);
        else
            selected.Remove(key);
    }

    private void Queue()
    {
        isBusy = true;
        error = null;
        Run(async _ =>
        {
            try
            {
                var request = new PackageBuildRequest
                {
                    PackageProject = packageProject.Length == 0 ? null : packageProject,
                    Targets = PackageCatalog.ToRequest(selected)
                };
                var job = await session.Client.EnqueuePackageBuildAsync(project.Id, request);
                session.PackageTargets.Save(project.Id, selected);
                session.CloseDialog();
                await session.Refresh();
                session.Go(new JobRoute(job.Id, new ProjectRoute(project.Id)));
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            finally
            {
                isBusy = false;
            }
        });
    }
}
