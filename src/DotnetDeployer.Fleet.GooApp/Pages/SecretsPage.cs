namespace DotnetDeployer.Fleet.GooApp.Pages;

internal sealed class SecretsPage(FleetSession session) : Cell
{
    protected override Blob Build()
    {
        var viewport = Viewport.Of(Host);
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header(viewport, "Secrets", "Environment variables every project receives. A project's own secrets are on its page.", null),
                new Column
                {
                    FlexGrow = 1,
                    FlexShrink = 1,
                    FlexBasis = 0,
                    MinHeight = 0,
                    Padding = Ui.PagePadding(viewport),
                    Children = [Mount(() => new SecretsEditor(session, null), "global-secrets")]
                }
            ]
        };
    }
}

/// <summary>Lists and edits the global secrets or, given a project, that project's.</summary>
internal sealed class SecretsEditor(FleetSession session, Guid? projectId) : Cell
{
    private IReadOnlyList<Secret>? secrets;
    private string? error;
    private string newName = "";
    private string newValue = "";
    private bool isBusy;
    private Guid? editing;
    private string editedName = "";
    private string editedValue = "";

    private bool CanAdd => !isBusy && !string.IsNullOrWhiteSpace(newName) && newValue.Length > 0;

    protected override void Mounted() => Run(_ => Load());

    protected override Blob Build()
    {
        var stacked = Viewport.Of(Host).ContentWidth < 700;
        var form = Ui.Panel(new Row
        {
            Gap = 12,
            AlignItems = AlignItems.End,
            FlexWrap = stacked ? FlexWrap.Wrap : FlexWrap.NoWrap,
            Children = Ui.Children(
                Grow(session.Typing.Field(new TextField(newName, value => newName = value, "NUGET_API_KEY") { Label = "Name" })),
                Grow(session.Typing.Field(new TextField(newValue, value => newValue = value) { Label = "Value", Password = true, RevealPassword = true, OnSubmit = _ => Add() })),
                Ui.Button("Add", Add, Icons.Plus, primary: true, disabled: !CanAdd),
                Ui.Button("Import .env", () => _ = Import(), Icons.Import, disabled: isBusy || secrets is null))
        });
        form.Padding = 18;

        return new Column
        {
            FlexGrow = 1,
            FlexShrink = 1,
            FlexBasis = 0,
            MinHeight = 0,
            Gap = 16,
            Handle = session.PageScroll,
            OverflowY = Overflow.Scroll,
            Children =
            [
                form,
                secrets switch
                {
                    null when error is not null => Ui.Empty("Cannot load secrets", error, Ui.Button("Try again", () => Run(_ => Load()))),
                    null => Ui.Loading("Loading secrets…"),
                    { Count: 0 } => Ui.Empty("No secrets yet", "Add one above, or import them from a .env file."),
                    _ => Ui.Panel([.. secrets.SelectMany((secret, index) => index == 0
                        ? new[] { SecretRow(secret, stacked) }
                        : [Ui.Divider(), SecretRow(secret, stacked)])])
                }
            ]
        };
    }

    private Blob SecretRow(Secret secret, bool stacked)
    {
        var isEditing = editing == secret.Id;
        return new Row
        {
            Key = secret.Id.ToString(),
            Gap = 12,
            FlexWrap = stacked && isEditing ? FlexWrap.Wrap : FlexWrap.NoWrap,
            MinHeight = 54,
            FlexShrink = 0,
            AlignItems = AlignItems.Center,
            Padding = new Edges(8, 12, 8, 18),
            Children = isEditing
                ?
                [
                    Grow(session.Typing.Field(new TextField(editedName, value => editedName = value) { AccessibilityName = "Secret name" })),
                    Grow(session.Typing.Field(new TextField(editedValue, value => editedValue = value, "New value (blank keeps the current one)") { AccessibilityName = "Secret value", Password = true, RevealPassword = true })),
                    Ui.Button("Cancel", () => editing = null),
                    Ui.Button("Save", () => Save(secret), primary: true, disabled: isBusy || string.IsNullOrWhiteSpace(editedName))
                ]
                :
                [
                    .. SecretFacts(secret, stacked),
                    Ui.IconButton(Icons.Pencil, $"Edit {secret.Name}", () => Edit(secret)),
                    Ui.IconButton(Icons.Trash, $"Delete {secret.Name}", () => ConfirmDelete(secret))
                ]
        };
    }

    private static Blob[] SecretFacts(Secret secret, bool stacked)
    {
        var name = Ui.Code(secret.Name, 14);
        var changed = Ui.Muted($"changed {RelativeTimeFormatter.Format(secret.UpdatedAt, DateTimeOffset.UtcNow)}");
        return stacked
            ? [Grow(name, changed)]
            : [Grow(name), Grow(Ui.Muted("••••••••")), changed];
    }

    /// <summary>Takes the free width, and a line of its own where the row wraps and it would be left with too little.</summary>
    private static Blob Grow(params Blob[] content) => new Column { FlexGrow = 1, FlexShrink = 1, FlexBasis = 200, MinWidth = 0, Children = [.. content] };

    private async Task Load()
    {
        error = null;
        try
        {
            var loaded = projectId is { } id
                ? await session.Client.GetProjectSecretsAsync(id)
                : await session.Client.GetSecretsAsync();
            secrets = loaded.OrderBy(secret => secret.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
    }

    private void Add()
    {
        if (!CanAdd)
            return;

        Change("Cannot add secret", async () =>
        {
            await Create(newName.Trim(), newValue);
            newName = "";
            newValue = "";
        });
    }

    private void Edit(Secret secret)
    {
        editing = secret.Id;
        editedName = secret.Name;
        editedValue = "";
    }

    private void Save(Secret secret) => Change("Cannot save secret", async () =>
    {
        await Update(secret.Id, editedName.Trim(), editedValue);
        editing = null;
    });

    private void ConfirmDelete(Secret secret) => session.Confirm(
        "Delete secret?",
        $"Delete the secret \"{secret.Name}\"? This cannot be undone.",
        "Delete",
        () =>
        {
            Change("Cannot delete secret", () => projectId is { } id
                ? session.Client.DeleteProjectSecretAsync(id, secret.Id)
                : session.Client.DeleteSecretAsync(secret.Id));
            return Task.CompletedTask;
        });

    private void Change(string failureTitle, Func<Task> operation)
    {
        isBusy = true;
        Run(async _ =>
        {
            await session.Try(failureTitle, operation);
            await Load();
            isBusy = false;
        });
    }

    private Task Import() => session.Try("Cannot import secrets", async () =>
    {
        var picked = await session.PickFile("Import secrets", new FileDialogFilter("All files", "*"));
        if (picked is null)
            return;

        await using var stream = await picked.OpenReadAsync();
        using var reader = new StreamReader(stream);
        var lines = (await reader.ReadToEndAsync()).ReplaceLineEndings("\n").Split('\n');

        var plan = SecretImportPlan.For(EnvFile.Parse(lines), (secrets ?? []).Select(secret => secret.Name));
        if (plan.IsEmpty)
        {
            session.Inform("Nothing to import", $"\"{picked.Name}\" has no KEY=value entries.");
            return;
        }

        session.Confirm("Import secrets?", plan.Describe(), "Import", () => Apply(plan));
    });

    private async Task Apply(SecretImportPlan plan)
    {
        var created = new List<string>();
        var overwritten = new List<string>();
        var failed = new List<(string Name, string Reason)>();

        foreach (var (name, value) in plan.ToCreate)
            await Attempt(name, created, () => Create(name, value));

        foreach (var (name, value) in plan.ToOverwrite)
            await Attempt(name, overwritten, () => Update((secrets ?? []).First(secret => secret.Name == name).Id, name, value));

        await Load();
        Rebuild();
        session.Inform("Import finished", new SecretImportSummary(created, overwritten, failed).Describe());

        async Task Attempt(string name, List<string> done, Func<Task> operation)
        {
            try
            {
                await operation();
                done.Add(name);
            }
            catch (Exception ex)
            {
                failed.Add((name, ex.Message));
            }
        }
    }

    private Task Create(string name, string value) => projectId is { } id
        ? session.Client.CreateProjectSecretAsync(id, name, value)
        : session.Client.CreateSecretAsync(name, value);

    private Task Update(Guid secretId, string name, string value) => projectId is { } id
        ? session.Client.UpdateProjectSecretAsync(id, secretId, name, value)
        : session.Client.UpdateSecretAsync(secretId, name, value);
}
