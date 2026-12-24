using System.Globalization;
using WorkerInfo = DotnetDeployer.Fleet.Api.Client.FleetApiClient.WorkerInfo;

namespace DotnetDeployer.Fleet.GooApp.Pages;

internal sealed class WorkersPage(FleetSession session) : Cell
{
    protected override Blob Build()
    {
        var viewport = Viewport.Of(Host);
        var workers = session.Workers.Value;
        return new Column
        {
            FlexGrow = 1,
            MinHeight = 0,
            Children =
            [
                Ui.Header(viewport, "Workers", workers is null ? null : Summary(workers), null,
                    Ui.IconButton(Icons.Refresh, "Refresh", () => _ = session.Refresh())),
                workers switch
                {
                    null => Ui.Loading("Loading workers…"),
                    { Count: 0 } => Ui.Empty("No workers yet", "Run \"fleet worker\" on a machine to connect it to this coordinator."),
                    _ => Ui.Scroll(session, viewport, [.. InDisplayOrder(workers).Select(worker => Mount(worker, () => new WorkerCard(session), worker.Id.ToString()))])
                }
            ]
        };
    }

    // Busy and online share a group so a worker does not jump around every time it takes a job.
    private static IEnumerable<WorkerInfo> InDisplayOrder(IEnumerable<WorkerInfo> workers) => workers
        .OrderBy(worker => worker.Status == WorkerStatus.Offline ? 1 : 0)
        .ThenBy(worker => worker.Name, StringComparer.OrdinalIgnoreCase)
        .ThenBy(worker => worker.Id);

    private static string Summary(IReadOnlyList<WorkerInfo> workers)
    {
        var connected = workers.Count(worker => worker.Status != WorkerStatus.Offline);
        return $"{connected} of {workers.Count} connected";
    }
}

internal sealed class WorkerCard(FleetSession session) : Cell<WorkerInfo>
{
    private double? editedLimit;
    private bool isSaving;

    protected override Blob Build()
    {
        var palette = Palette.Current;
        var worker = Props;
        var panel = Ui.Panel(
            new Row
            {
                Gap = 12,
                RowGap = 4,
                FlexWrap = FlexWrap.Wrap,
                AlignItems = AlignItems.Center,
                Children = Ui.Children(
                    Ui.Icon(Icons.Workers, 22, palette.Muted),
                    Ui.Title(worker.Name),
                    Status(worker.Status),
                    worker.IsEmbedded ? Ui.Muted("embedded") : null,
                    Ui.Spacer(),
                    VersionDisplay.VisibleWithPrefix(worker.Version) is { Length: > 0 } version ? Ui.Code(version, color: palette.Muted) : null,
                    Ui.IconButton(Icons.Trash, $"Remove {worker.Name}", ConfirmRemoval))
            },
            worker.CurrentJobId is not { } jobId ? null : new Row
            {
                Children = [Ui.Button($"Building {worker.CurrentJobProjectName ?? "a project"}", () => session.Go(new JobRoute(jobId, new SectionRoute(Section.Workers))), Icons.Rocket)]
            },
            Mismatch(worker) is { } mismatch ? Ui.Label(mismatch, 13, palette.Warning, wrap: true) : null,
            new Row
            {
                Gap = 36,
                RowGap = 14,
                FlexWrap = FlexWrap.Wrap,
                AlignItems = AlignItems.End,
                Children = Ui.Children(
                    Fact("Machine", Machine(worker), 260),
                    worker.CpuModel is { Length: > 0 } cpu ? Fact("Processor", cpu, 200) : null,
                    worker.Environment?.FreeDiskMb is { } free ? Fact("Free disk", $"{Gigabytes(free)} GB") : null,
                    Fact("Last seen", LocalTimestampFormatter.Format(worker.LastSeenAt), 140),
                    DiskLimit(worker))
            });
        panel.Padding = 20;
        panel.Gap = 16;
        return panel;
    }

    private Blob DiskLimit(WorkerInfo worker)
    {
        var value = editedLimit ?? worker.MaxDiskUsageGb;
        var changed = Math.Abs(value - worker.MaxDiskUsageGb) >= 0.001;
        return new Row
        {
            Gap = 10,
            AlignItems = AlignItems.End,
            Children = Ui.Children(
                new Container
                {
                    Width = 170,
                    Children = [session.Typing.Field(new NumberInput(value, edited => editedLimit = edited, 0, null, 1) { Label = "Repository cache (GB)" })]
                },
                changed ? Ui.Button("Save", SaveLimit, primary: true, disabled: isSaving) : null)
        };
    }

    private void SaveLimit()
    {
        if (editedLimit is not { } limit)
            return;

        isSaving = true;
        Run(async _ =>
        {
            if (await session.Try("Cannot save worker settings", () => session.Client.UpdateWorkerConfigAsync(Props.Id, limit)))
            {
                await session.Refresh();
                editedLimit = null;
                session.Notify("Worker settings saved");
            }

            isSaving = false;
        });
    }

    private void ConfirmRemoval()
    {
        var worker = Props;
        var message = $"Remove the worker \"{worker.Name}\" from the fleet? Builds it is running or has been assigned will be marked as failed.";
        if (worker.Status != WorkerStatus.Offline)
            message += " It is still connected: it will stop receiving builds and has to be registered again to rejoin.";

        session.Confirm("Remove worker?", message, "Remove", () => session.Try("Cannot remove worker", async () =>
        {
            await session.Client.DeleteWorkerAsync(worker.Id);
            await session.Refresh();
        }));
    }

    private string? Mismatch(WorkerInfo worker)
    {
        var coordinator = session.Health.Value?.Version;
        return VersionDisplay.Differ(worker.Version, coordinator)
            ? $"This worker runs {VersionDisplay.VisibleWithPrefix(worker.Version)} but the coordinator runs {VersionDisplay.VisibleWithPrefix(coordinator)}. Update the worker so they match."
            : null;
    }

    private static Blob Status(WorkerStatus status)
    {
        var color = Palette.Current.Of(status switch
        {
            WorkerStatus.Online => Tone.Success,
            WorkerStatus.Busy => Tone.Info,
            _ => Tone.Danger
        });
        return new Row { Gap = 7, AlignItems = AlignItems.Center, Children = [Ui.Dot(color), Ui.Label(status.ToString(), 13, color, 500)] };
    }

    private static Blob Fact(string name, string value, float minWidth = 0) =>
        new Column { Gap = 2, MinWidth = minWidth, Children = [Ui.Muted(name, 12), Ui.Label(value, wrap: true)] };

    private static string Machine(WorkerInfo worker)
    {
        var parts = new[]
        {
            worker.OperatingSystem,
            worker.Architecture,
            worker.ProcessorCount > 0 ? $"{worker.ProcessorCount} cores" : null,
            worker.TotalMemoryMb > 0 ? $"{Gigabytes(worker.TotalMemoryMb)} GB" : null
        }.Where(part => !string.IsNullOrWhiteSpace(part)).ToList();
        return parts.Count == 0 ? "Not reported" : string.Join(" · ", parts);
    }

    private static string Gigabytes(long megabytes) => (megabytes / 1024.0).ToString("0.#", CultureInfo.CurrentCulture);
}
