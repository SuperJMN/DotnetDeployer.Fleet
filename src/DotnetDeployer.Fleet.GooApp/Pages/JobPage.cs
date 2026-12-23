namespace DotnetDeployer.Fleet.GooApp.Pages;

/// <summary>One job: what it is doing or did, where its time went, what it produced and its log.</summary>
internal sealed class JobPage(FleetSession session, JobRoute route) : Cell
{
    private const string OverviewTab = "overview";
    private const string LogTab = "log";
    private static readonly TimeSpan PhaseRefreshPeriod = TimeSpan.FromSeconds(2);

    private readonly ElementHandle overview = new();
    private DeploymentJob? job;
    private IReadOnlyList<JobPhase>? phases;
    private IReadOnlyList<PackageArtifact> artifacts = [];
    private bool isMissing;
    private bool isLoading;
    private string tab = OverviewTab;

    private bool IsActive => job is not null && JobStatusDisplay.IsActive(job.Status);

    protected override void Mounted()
    {
        job = session.Jobs.Value?.FirstOrDefault(candidate => candidate.Id == route.JobId);
        Run(_ => Load());
        Every(TimeSpan.FromSeconds(1), () =>
        {
            if (IsActive) Rebuild();
        });
        Every(PhaseRefreshPeriod, () =>
        {
            // NuGet verification finishes after the job does.
            if (IsActive || job?.NuGetVerification == NuGetVerificationStatus.Pending) Run(_ => Load());
        });
    }

    protected override Blob Build()
    {
        if (job is null)
        {
            return isMissing
                ? Ui.Empty("This job no longer exists", "It was cleared from the coordinator.", Ui.Button("Back", session.GoBack))
                : Ui.Loading("Loading job…");
        }

        var viewport = Viewport.Of(Host);
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header(viewport, $"{session.ProjectName(job.ProjectId)} · {JobNaming.Title(job)}", null, Ui.BackButton(session),
                    JobActions.IsCancelable(job) ? Ui.Button("Cancel job", ConfirmCancel, Icons.Stop) : null),
                new Column
                {
                    FlexGrow = 1,
                    FlexShrink = 1,
                    FlexBasis = 0,
                    MinHeight = 0,
                    Gap = 16,
                    Padding = Ui.PagePadding(viewport),
                    Children = Ui.Children(viewport.IsCompact || viewport.IsShort ? Tabbed(job, viewport) : Stacked(job, viewport))
                }
            ]
        };
    }

    private Blob?[] Stacked(DeploymentJob current, Viewport viewport) =>
    [
        Facts(current),
        Error(current),
        TimelinePanel(viewport, Length.Percent(42)),
        artifacts.Count == 0 ? null : ArtifactsPanel(),
        Log()
    ];

    /// <summary>Where the panels do not fit one above the other, the log gets a tab of its own.</summary>
    private Blob?[] Tabbed(DeploymentJob current, Viewport viewport) =>
    [
        new TabBar([new NavigationItem { Id = OverviewTab, Label = "Overview" }, new NavigationItem { Id = LogTab, Label = "Log" }], tab, id => tab = id),
        tab == LogTab
            ? Log()
            : ArrowScroll.Over(session, overview, "Overview", new Column
            {
                Key = OverviewTab,
                Handle = overview,
                FlexGrow = 1,
                FlexShrink = 1,
                FlexBasis = 0,
                MinHeight = 0,
                Gap = 16,
                OverflowY = Overflow.Scroll,
                Children = Ui.Children(Facts(current), Error(current), TimelinePanel(viewport, null), artifacts.Count == 0 ? null : ArtifactsPanel())
            })
    ];

    private Blob Log() => Mount(() => new LogView(session, route.JobId, OnLogEnded), LogTab);

    private static Blob? Error(DeploymentJob current) => current.ErrorMessage is { Length: > 0 } error ? ErrorPanel(error) : null;

    private Blob Facts(DeploymentJob current)
    {
        var row = new Row
        {
            Gap = 32,
            RowGap = 10,
            FlexWrap = FlexWrap.Wrap,
            FlexShrink = 0,
            AlignItems = AlignItems.Center,
            Children = Ui.Children(
                Ui.Status(current),
                Fact("Elapsed", Ui.Code(JobDurationFormatter.Format(current.GetElapsedDurationMs(DateTimeOffset.UtcNow)))),
                session.WorkerName(current.WorkerId) is { } worker ? Fact("Worker", Ui.Label(worker, 13)) : null,
                JobNaming.ShortSha(current.TriggerCommitSha) is { } sha ? Fact("Commit", Ui.Code(sha)) : null,
                Fact("Queued", Ui.Label(LocalTimestampFormatter.Format(current.InitialEnqueuedAt ?? current.EnqueuedAt), 13)),
                Fact("Started by", Ui.Label(current.IsAutoTriggered ? "polling" : "hand", 13)))
        };

        return !IsActive ? row : new Column { Gap = 12, FlexShrink = 0, Children = [row, FlightProgress.Bar(current)] };
    }

    private static Blob Fact(string name, Blob value) => new Row { Gap = 7, AlignItems = AlignItems.Center, Children = [Ui.Muted(name), value] };

    private static Blob ErrorPanel(string error)
    {
        var palette = Palette.Current;
        var text = Ui.Label(error, 13, wrap: true);
        text.Selectable = true;
        return new Row
        {
            Gap = 10,
            FlexShrink = 0,
            Padding = 14,
            BorderRadius = 8,
            BackgroundColor = palette.Danger.WithOpacity(0.13),
            Children = [Ui.Icon(Icons.Alert, 18, palette.Danger), text]
        };
    }

    private Blob TimelinePanel(Viewport viewport, Length? maxHeight)
    {
        if (phases is null)
            return Ui.Loading("Loading phases…");

        var bars = PhaseTimeline.Build(phases, DateTimeOffset.UtcNow);
        if (bars.Count == 0)
            return Ui.Muted("This job has not reported any phase.");

        var panel = Ui.Panel([.. bars.Select(bar => PhaseRow(bar, viewport))]);
        panel.Padding = new Edges(12, viewport.IsCompact ? 14 : 18);
        if (maxHeight is { } limit)
        {
            panel.FlexShrink = 1;
            panel.MaxHeight = limit;
            panel.OverflowY = Overflow.Scroll;
        }

        return panel;
    }

    /// <summary>A phase placed where it happened, so gaps, overlaps and the slowest step stand out.</summary>
    private static Blob PhaseRow(PhaseBar bar, Viewport viewport)
    {
        var palette = Palette.Current;
        var color = bar.IsOpen ? palette.Accent : bar.Phase.Status == PhaseStatus.Fail ? palette.Danger : palette.Success;
        return new Row
        {
            Key = bar.Phase.Id.ToString(),
            Height = 25,
            Gap = 14,
            FlexShrink = 0,
            AlignItems = AlignItems.Center,
            Children =
            [
                new Row
                {
                    Width = viewport.IsCompact ? 150 : 250,
                    FlexShrink = 0,
                    Padding = new Edges(0, 0, 0, bar.Depth * 16),
                    Children = [Ui.Label(PhaseNameFormatter.Format(bar.Phase.Name), 13, bar.Depth == 0 ? palette.Text : palette.Muted)]
                },
                new Container
                {
                    FlexGrow = 1,
                    FlexShrink = 1,
                    FlexBasis = 0,
                    Height = 10,
                    Children =
                    [
                        new Container
                        {
                            Position = PositionType.Absolute,
                            Left = Length.Percent(bar.Offset * 100),
                            Width = Length.Percent(bar.Extent * 100),
                            MinWidth = 3,
                            Height = 10,
                            BorderRadius = 2,
                            BackgroundColor = bar.Depth == 0 ? color : color.WithOpacity(0.55)
                        }
                    ]
                },
                new Row
                {
                    Width = 64,
                    FlexShrink = 0,
                    JustifyContent = JustifyContent.End,
                    Children = [Ui.Code(JobDurationFormatter.Format((long)bar.Duration.TotalMilliseconds), 12, palette.Muted)]
                }
            ]
        };
    }

    private Blob ArtifactsPanel()
    {
        var panel = Ui.Panel([.. artifacts.Select(artifact => new Row
        {
            Key = artifact.RelativePath,
            Gap = 14,
            FlexShrink = 0,
            AlignItems = AlignItems.Center,
            Children =
            [
                Ui.Icon(Icons.Package, 18, Palette.Current.Muted),
                Ui.Label(artifact.FileName, weight: 500),
                Ui.Muted(FormatSize(artifact.SizeBytes)),
                Ui.Spacer(),
                Ui.IconButton(Icons.Download, $"Save {artifact.FileName}", () => _ = Save(artifact))
            ]
        })]);
        panel.Padding = new Edges(8, 18);
        panel.MaxHeight = 160;
        panel.OverflowY = Overflow.Scroll;
        return panel;
    }

    private async Task Load()
    {
        if (isLoading)
            return;

        isLoading = true;
        try
        {
            job = await session.Client.GetJobAsync(route.JobId);
            isMissing = job is null;
            phases = await session.Client.GetJobPhasesAsync(route.JobId);
            if (job?.Kind == JobKind.PackageBuild)
                artifacts = await session.Client.GetJobArtifactsAsync(route.JobId);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            job = null;
            isMissing = true;
        }
        catch (Exception ex)
        {
            // While the job runs this repeats on its own, and the banner already reports a lost connection.
            if (phases is null)
                session.Notify("Cannot load job", ex.Message, Tone.Danger);
            phases ??= [];
        }
        finally
        {
            isLoading = false;
        }
    }

    private void OnLogEnded() => Run(async _ =>
    {
        await Load();
        await session.Refresh();
    });

    private void ConfirmCancel() => session.Confirm(
        "Cancel job?",
        "The worker stops as soon as it can. Whatever it has already published stays published.",
        "Cancel job",
        () => session.Try("Cannot cancel job", async () =>
        {
            await session.Client.CancelJobAsync(route.JobId);
            await Load();
            Rebuild();
        }), "Keep running");

    private Task Save(PackageArtifact artifact) => session.Try("Cannot save package", async () =>
    {
        var picked = await Host.ShowFileDialogAsync(FileDialogKind.SaveFile, new FileDialogOptions(title: "Save package", suggestedName: artifact.FileName));
        if (picked is not { Count: > 0 })
            return;

        await using (var source = await session.Client.OpenJobArtifactStreamAsync(route.JobId, artifact.RelativePath))
        await using (var target = await picked[0].OpenWriteAsync())
            await source.CopyToAsync(target);

        session.Notify($"Saved {artifact.FileName}");
    });

    private static string FormatSize(long bytes) => bytes switch
    {
        >= 1024 * 1024 => $"{bytes / 1024d / 1024d:0.0} MB",
        >= 1024 => $"{bytes / 1024d:0.0} KB",
        _ => $"{bytes} B"
    };
}
