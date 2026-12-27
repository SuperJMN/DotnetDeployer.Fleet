using CoreHealth = DotnetDeployer.Fleet.Api.Client.FleetApiClient.HealthResponse;
using WorkerInfo = DotnetDeployer.Fleet.Api.Client.FleetApiClient.WorkerInfo;

namespace DotnetDeployer.Fleet.GooApp.Session;

internal enum SignInState
{
    Connecting,
    SignedOut,
    SignedIn
}

/// <summary>
/// What the whole app shares: the connection to the coordinator, the last data read from it,
/// where the user is and what is shown on top. It lives on the UI thread; views read its
/// <see cref="State{T}"/> values while building and are rebuilt when they change.
/// </summary>
internal sealed class FleetSession
{
    public static readonly TimeSpan RefreshPeriod = TimeSpan.FromSeconds(5);

    private readonly ISettingsService settings;
    private readonly Dictionary<Guid, ImageSource?> icons = [];
    private bool isRefreshing;
    private Dictionary<Guid, ElementHandle> menuButtons = [];
    private ElementHandle? dialogOpener;

    public FleetSession(ISettingsService settings, IPackageTargetSelectionStore packageTargets, bool hasRemote = false)
    {
        Typing = new RemoteTyping(hasRemote);
        this.settings = settings;
        PackageTargets = packageTargets;
        Theme = new State<AppTheme>(settings.GetTheme());
        ProjectSort = new State<ProjectSortOrder>(settings.GetProjectSortOrder());

        var handler = new UnauthorizedHandler();
        Client = new FleetApiClient(handler, handler, handler.Unauthorized);
        // The handler reports from whichever thread received the response.
        Client.Unauthorized.Subscribe(_ => Application.Post(OnUnauthorized));
    }

    public FleetApiClient Client { get; }
    public IPackageTargetSelectionStore PackageTargets { get; }

    public State<SignInState> SignIn { get; } = new(SignInState.Connecting);
    public State<Route> Route { get; } = new(new SectionRoute(Section.Projects));
    public State<AppTheme> Theme { get; }
    public State<ProjectSortOrder> ProjectSort { get; }

    public State<IReadOnlyList<Project>?> Projects { get; } = new(null);
    public State<IReadOnlyList<DeploymentJob>?> Jobs { get; } = new(null);
    public State<IReadOnlyList<WorkerInfo>?> Workers { get; } = new(null);
    public State<int> IconsVersion { get; } = new(0);

    public State<CoreHealth?> Health { get; } = new(null);
    /// <summary>Why the coordinator cannot be read right now, or null while it answers.</summary>
    public State<string?> ConnectionError { get; } = new(null);

    public State<IReadOnlyList<ToastItem>> Toasts { get; } = new([]);
    public State<Func<Blob>?> Dialog { get; } = new(null);

    public RemoteTyping Typing { get; }

    /// <summary>The window file dialogs belong to.</summary>
    public Window? FileDialogOwner { get; set; }

    public string Endpoint => settings.GetEndpoint() ?? "http://localhost:5000";
    public LoginCredentials? Credentials => settings.GetCredentials();

    // ── Navigation ───────────────────────────────────────────────────────────

    /// <summary>The project or job that going back has just left. Its row takes the focus again.</summary>
    public Guid? ReturnedFrom { get; private set; }

    /// <summary>What scrolls the current page, when the whole page does.</summary>
    public ElementHandle PageScroll { get; private set; } = new();

    /// <summary>Whether the focused area uses up and down to scroll instead of moving the focus.</summary>
    public bool ScrollsWithArrows { get; set; }

    public bool CanGoBack => Route.Value is not SectionRoute;

    public void Go(Route route) => Show(route, null);

    public void GoBack()
    {
        if (Route.Value is JobRoute job)
            Show(job.From, job.JobId);
        else if (Route.Value is ProjectRoute project)
            Show(new SectionRoute(Section.Projects), project.ProjectId);
    }

    private void Show(Route route, Guid? returnedFrom)
    {
        ReturnedFrom = returnedFrom;
        ScrollsWithArrows = false;
        PageScroll = new ElementHandle();
        menuButtons = [];
        dialogOpener = null;
        Route.Value = route;
    }

    // ── Connection ───────────────────────────────────────────────────────────

    /// <summary>Resumes the stored session, or falls back to the sign-in screen.</summary>
    public async Task Start()
    {
        if (string.IsNullOrWhiteSpace(settings.GetEndpoint()))
        {
            SignIn.Value = SignInState.SignedOut;
            return;
        }

        SignIn.Value = SignInState.Connecting;
        Client.SetBaseAddress(Endpoint);

        if (settings.GetToken() is { Length: > 0 } token)
        {
            Client.SetToken(token);
            if ((await Result.Try(() => Client.GetSession())).IsSuccess)
            {
                await EnterFleet();
                return;
            }
        }

        if (Credentials is { } credentials
            && (await SignInWith(Endpoint, credentials.Username, credentials.Password)).IsSuccess)
            return;

        SignIn.Value = SignInState.SignedOut;
    }

    public async Task<Result> SignInWith(string endpoint, string username, string password)
    {
        var url = endpoint.Trim().TrimEnd('/');
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return Result.Failure("Enter the coordinator address, such as http://localhost:5000.");

        Client.ClearToken();
        Client.SetBaseAddress(url);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        var health = await Result.Try(() => Client.GetHealthAsync(timeout.Token));
        if (health.IsFailure)
        {
            return Result.Failure(timeout.IsCancellationRequested
                ? $"No answer from {url}. Check that the coordinator is running."
                : $"Cannot reach {url}: {health.Error}");
        }

        try
        {
            var login = await Client.LoginAsync(username, password);
            if (login is null)
                return Result.Failure("The coordinator did not return a session. Try again.");

            settings.SetEndpoint(url);
            settings.SetToken(login.Token);
            settings.SetCredentials(username, password);
            Client.SetToken(login.Token);
        }
        catch (HttpRequestException ex)
        {
            return Result.Failure(ex.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? "Wrong user name or password."
                : $"Cannot sign in: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result.Failure($"Cannot sign in: {ex.Message}");
        }

        await EnterFleet();
        return Result.Success();
    }

    public void SignOut()
    {
        settings.ClearToken();
        settings.ClearCredentials();
        LeaveFleet();
    }

    private async Task EnterFleet()
    {
        SignIn.Value = SignInState.SignedIn;
        await Refresh();
    }

    private void OnUnauthorized()
    {
        // A rejected login also answers 401, but then nobody is signed in.
        if (SignIn.Value != SignInState.SignedIn)
            return;

        settings.ClearToken();
        LeaveFleet();
        Notify("Session expired", "Sign in again to keep working.", Tone.Warning);
    }

    private void LeaveFleet()
    {
        Client.ClearToken();
        SignIn.Value = SignInState.SignedOut;
        Dialog.Value = null;
        Projects.Value = null;
        Jobs.Value = null;
        Workers.Value = null;
        Health.Value = null;
        ConnectionError.Value = null;
        icons.Clear();
        Go(new SectionRoute(Section.Projects));
    }

    // ── Data ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Reads projects, jobs, workers and health again. A failure keeps what was already on
    /// screen and is reported through <see cref="ConnectionError"/>.
    /// </summary>
    public async Task Refresh()
    {
        if (isRefreshing || SignIn.Value != SignInState.SignedIn)
            return;

        isRefreshing = true;
        try
        {
            var projects = Client.GetProjectsAsync();
            var jobs = Client.GetAllJobsAsync();
            var workers = Client.GetWorkersAsync();
            var health = Client.GetHealthAsync();
            await Task.WhenAll(projects, jobs, workers, health);

            // Signed out while waiting: these answers belong to the previous session.
            if (SignIn.Value != SignInState.SignedIn)
                return;

            Projects.Value = projects.Result;
            Jobs.Value = jobs.Result.OrderByDescending(job => job.EnqueuedAt).ToList();
            Workers.Value = workers.Result;
            Health.Value = health.Result;
            ConnectionError.Value = null;
            _ = LoadMissingIcons();
        }
        catch (Exception ex)
        {
            ConnectionError.Value = ex.Message;
        }
        finally
        {
            isRefreshing = false;
        }
    }

    public Project? FindProject(Guid id) => Projects.Value?.FirstOrDefault(project => project.Id == id);

    public string ProjectName(Guid id) => FindProject(id)?.Name ?? $"Project {id.ToString("N")[..8]}";

    public string? WorkerName(Guid? id) => id is null
        ? null
        : Workers.Value?.FirstOrDefault(worker => worker.Id == id)?.Name ?? id.Value.ToString("N")[..8];

    public ImageSource? Icon(Guid projectId)
    {
        _ = IconsVersion.Value;
        return icons.GetValueOrDefault(projectId);
    }

    public Task ReloadIcon(Guid projectId)
    {
        icons.Remove(projectId);
        return LoadMissingIcons();
    }

    private async Task LoadMissingIcons()
    {
        var missing = (Projects.Value ?? []).Select(project => project.Id).Where(id => !icons.ContainsKey(id)).ToList();
        foreach (var id in missing)
            icons[id] = null;

        await Task.WhenAll(missing.Select(async id =>
        {
            var bytes = await Result.Try(() => Client.GetProjectIcon(id));
            if (bytes.IsFailure)
            {
                icons.Remove(id);
                return;
            }

            if (bytes.Value is not { Length: > 0 } encoded || ImageSource.TryDecode(encoded) is not { } icon)
                return;

            icons[id] = icon;
            IconsVersion.Value++;
        }));
    }

    // ── Preferences ──────────────────────────────────────────────────────────

    public void SetTheme(AppTheme theme)
    {
        settings.SetTheme(theme);
        Theme.Value = theme;
    }

    public void SetProjectSort(ProjectSortOrder order)
    {
        settings.SetProjectSortOrder(order);
        ProjectSort.Value = order;
    }

    // ── Feedback ─────────────────────────────────────────────────────────────

    public void Notify(string title, string? detail = null, Tone tone = Tone.Success) =>
        Toasts.Value = [.. Toasts.Value, new ToastItem(Guid.NewGuid().ToString("N"), title, detail, tone.ToWidget())];

    public void Dismiss(string toastId) =>
        Toasts.Value = Toasts.Value.Where(toast => toast.Id != toastId).ToList();

    /// <summary>Runs an operation and shows a failure as a notification. Returns whether it succeeded.</summary>
    public async Task<bool> Try(string failureTitle, Func<Task> operation)
    {
        try
        {
            await operation();
            return true;
        }
        catch (Exception ex)
        {
            Notify(failureTitle, ex.Message, Tone.Danger);
            return false;
        }
    }

    /// <summary>Lets the user choose a file. Null means they changed their mind.</summary>
    public async Task<PickedFile?> PickFile(string title, params FileDialogFilter[] filters)
    {
        if (FileDialogOwner is not { } owner)
            return null;

        var picked = await owner.ShowFileDialogAsync(FileDialogKind.OpenFile, new FileDialogOptions(title: title, filters: filters));
        return picked is { Count: > 0 } ? picked[0] : null;
    }

    public void Show(Func<Blob> dialog) => Dialog.Value = dialog;

    public void CloseDialog()
    {
        Dialog.Value = null;
        if (dialogOpener is not { } opener)
            return;

        dialogOpener = null;
        Application.Post(() => _ = FocusBehindDialog(opener));
    }

    /// <summary>
    /// Goo refuses to focus anything behind a dialog until it has drawn a frame without it, which
    /// takes a television a while.
    /// </summary>
    private async Task FocusBehindDialog(ElementHandle element)
    {
        for (var attempt = 0; attempt < 40 && Dialog.Value is null && !element.Focus(); attempt++)
            await Task.Delay(50);
    }

    /// <summary>The button that opens a project's menu on the current page.</summary>
    public ElementHandle MenuButtonOf(Guid projectId) =>
        menuButtons.TryGetValue(projectId, out var button) ? button : menuButtons[projectId] = new ElementHandle();

    /// <summary>
    /// Runs an action chosen in a menu. A dialog gives the focus back to what had it, which would be
    /// an item of a menu that is gone, so closing it focuses the menu's button instead.
    /// </summary>
    public void RunFromMenu(ElementHandle menuButton, Action action) => Application.Post(() =>
    {
        action();
        dialogOpener = Dialog.Value is null ? null : menuButton;
    });

    /// <summary>Asks before an action that cannot be undone. Only the confirm button runs it.</summary>
    public void Confirm(string title, string message, string confirmText, Func<Task> action, string? cancelText = null) =>
        Show(() => new Dialog
        {
            Open = true,
            Preset = DialogPreset.Destructive,
            Title = title,
            Content = Ui.Label(message, wrap: true),
            ConfirmText = confirmText,
            CancelText = cancelText,
            Style = Ui.DialogWidth(460),
            OnCancel = CloseDialog,
            OnConfirm = () =>
            {
                CloseDialog();
                _ = action();
            }
        });

    public void Inform(string title, string message) =>
        Show(() => new Dialog
        {
            Open = true,
            Title = title,
            Content = Ui.Label(message, wrap: true),
            Footer = new Row { JustifyContent = JustifyContent.End, Children = [Ui.Button("Close", CloseDialog)] },
            Style = Ui.DialogWidth(460),
            OnOpenChange = open =>
            {
                if (!open) CloseDialog();
            }
        });
}
