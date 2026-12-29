namespace DotnetDeployer.Fleet.GooApp.Dialogs;

/// <summary>Adds a project or, given one, edits it.</summary>
internal sealed class ProjectForm : Cell
{
    private const int DefaultPollingMinutes = 5;

    private readonly FleetSession session;
    private readonly Project? project;
    private string name;
    private string gitUrl;
    private string branch;
    private string gitToken = "";
    private bool removeToken;
    private string packageIds;
    private bool runTests;
    private bool isPolled;
    private double pollingMinutes;
    private string? error;
    private bool isBusy;

    public ProjectForm(FleetSession session, Project? project)
    {
        this.session = session;
        this.project = project;
        name = project?.Name ?? "";
        gitUrl = project?.GitUrl ?? "";
        branch = project?.Branch ?? "main";
        packageIds = string.Join(", ", project?.ExpectedPackageIds ?? []);
        runTests = project?.RunTestsBeforeDeploy ?? true;
        isPolled = project?.PollingIntervalMinutes > 0;
        pollingMinutes = isPolled ? project!.PollingIntervalMinutes : DefaultPollingMinutes;
    }

    private bool HasStoredToken => project?.HasGitToken == true;

    private bool CanSave => !isBusy
                            && !string.IsNullOrWhiteSpace(name)
                            && !string.IsNullOrWhiteSpace(gitUrl)
                            && !string.IsNullOrWhiteSpace(branch);

    protected override Blob Build() => new Dialog
    {
        Open = true,
        Preset = DialogPreset.Form,
        DismissPolicy = DialogDismissPolicy.EscapeOnly,
        Title = project is null ? "Add Project" : "Edit Project",
        ConfirmText = project is null ? "Add Project" : "Save",
        ConfirmDisabled = !CanSave,
        Style = Ui.DialogWidth(540),
        OnCancel = session.CloseDialog,
        OnConfirm = Save,
        Content = new Column
        {
            Gap = 16,
            Children = Ui.Children(
                session.Typing.Field(new TextField(name, value => name = value) { Label = "Name" }),
                session.Typing.Field(new TextField(gitUrl, value => gitUrl = value, "https://github.com/owner/repository") { Label = "Git URL" }),
                session.Typing.Field(new TextField(branch, value => branch = value) { Label = "Branch" }),
                session.Typing.Field(new TextField(gitToken, value => gitToken = value)
                {
                    Label = "Git token",
                    Description = HasStoredToken
                        ? "A token is stored. Leave this blank to keep it, or type a new one to replace it."
                        : "Only for private repositories.",
                    Password = true,
                    RevealPassword = true
                }),
                HasStoredToken && string.IsNullOrWhiteSpace(gitToken)
                    ? new Checkbox(removeToken, value => removeToken = value, "Remove the stored Git token")
                    : null,
                session.Typing.Field(new TextField(packageIds, value => packageIds = value)
                {
                    Label = "Pinned NuGet package IDs",
                    Description = "Separated by commas. A release that produces any other set fails before publishing."
                }),
                new Checkbox(runTests, value => runTests = value, "Run solution tests before deployment"),
                new Checkbox(isPolled, value => isPolled = value, "Deploy new commits automatically"),
                isPolled
                    ? session.Typing.Field(new NumberInput(pollingMinutes, value => pollingMinutes = value, 1, null, 1) { Label = "Minutes between checks" })
                    : null,
                error is null ? null : Ui.ErrorText(error))
        }
    };

    private void Save()
    {
        if (!CanSave)
            return;

        if (isPolled && (pollingMinutes < 1 || pollingMinutes != Math.Truncate(pollingMinutes)))
        {
            error = "The polling interval must be a whole number of minutes, 1 or more.";
            return;
        }

        isBusy = true;
        error = null;
        Run(async _ =>
        {
            try
            {
                await Send();
                session.CloseDialog();
                await session.Refresh();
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

    private Task Send()
    {
        var polling = isPolled ? (int)pollingMinutes : 0;
        var expectedPackageIds = ProjectFormState.ParsePackageIds(packageIds);
        if (project is null)
        {
            return session.Client.CreateProjectAsync(name.Trim(), gitUrl.Trim(), branch.Trim(), polling,
                string.IsNullOrWhiteSpace(gitToken) ? null : gitToken, runTests, expectedPackageIds);
        }

        // The coordinator keeps the stored token when it receives null and clears it when it receives "".
        var changedToken = !string.IsNullOrWhiteSpace(gitToken) ? gitToken : removeToken ? "" : null;
        return session.Client.UpdateProjectAsync(project.Id, name.Trim(), gitUrl.Trim(), branch.Trim(), polling,
            changedToken, runTests, expectedPackageIds);
    }
}
