namespace DotnetDeployer.Fleet.GooDesktop.Design;

/// <summary>
/// The latest jobs of a project as one bar each, oldest first: the colour is how it ended and
/// the height how long it took compared with the slowest one shown.
/// </summary>
internal static class RunHistory
{
    /// <summary>The compact version for lists. It is read, not operated.</summary>
    public static Blob Compact(IReadOnlyList<DeploymentJob> newestFirst, int capacity = 16)
    {
        var jobs = Latest(newestFirst, capacity);
        return new Row
        {
            Height = 26,
            Gap = 2,
            FlexShrink = 0,
            AlignItems = AlignItems.End,
            AccessibilityName = Summary(jobs),
            Children =
            [
                .. Enumerable.Range(0, capacity - jobs.Count).Select(_ => Bar(5, 3, Palette.Current.Border)),
                .. Heights(jobs, 7, 26).Select(item => Bar(5, item.Height, ColorOf(item.Job)))
            ]
        };
    }

    /// <summary>The large version of a project's page: every bar opens its job.</summary>
    public static Blob Large(IReadOnlyList<DeploymentJob> newestFirst, double width, Action<DeploymentJob> open)
    {
        var jobs = Latest(newestFirst, Math.Clamp((int)((width + 4) / 18), 1, 40));
        return new Row
        {
            Height = 72,
            Gap = 4,
            AlignItems = AlignItems.End,
            Children = [.. Heights(jobs, 12, 72).Select(item => Column(item.Job, item.Height, open))]
        };
    }

    private static Blob Column(DeploymentJob job, double height, Action<DeploymentJob> open)
    {
        var name = $"{JobNaming.Name(job)} · {JobStatusDisplay.Text(job.Status, job.NuGetVerification)} · {JobDurationFormatter.Format(job.GetElapsedDurationMs(DateTimeOffset.UtcNow))}";
        return new Tooltip(name, new Button
        {
            // The whole column takes the click, so short jobs are as easy to hit as long ones.
            Key = job.Id.ToString(),
            Width = 14,
            Height = 72,
            Padding = 0,
            FlexDirection = FlexDirection.Column,
            JustifyContent = JustifyContent.End,
            BackgroundColor = Color.Transparent,
            Cursor = Cursor.Pointer,
            AccessibilityName = name,
            HoverStyle = new Style { Opacity = 0.7 },
            FocusStyle = Ui.FocusRing(),
            OnClick = () => open(job),
            Children = [Bar(14, height, ColorOf(job))]
        });
    }

    private static List<DeploymentJob> Latest(IReadOnlyList<DeploymentJob> newestFirst, int capacity) =>
        newestFirst.Take(capacity).Reverse().ToList();

    private static IEnumerable<(DeploymentJob Job, double Height)> Heights(List<DeploymentJob> jobs, double lowest, double highest)
    {
        var now = DateTimeOffset.UtcNow;
        var durations = jobs.Select(job => (double)(job.GetElapsedDurationMs(now) ?? 0)).ToList();
        var longest = Math.Max(1, durations.DefaultIfEmpty().Max());
        return jobs.Zip(durations, (job, duration) => (job, lowest + (highest - lowest) * duration / longest));
    }

    private static Container Bar(double width, double height, Color color) => new()
    {
        Width = width,
        Height = height,
        FlexShrink = 0,
        BorderRadius = 1.5,
        BackgroundColor = color
    };

    private static Color ColorOf(DeploymentJob job) => Palette.Current.Of(JobStatusDisplay.Tone(job.Status));

    private static string Summary(List<DeploymentJob> jobs)
    {
        if (jobs.Count == 0)
            return "No jobs yet";

        var succeeded = jobs.Count(job => job.Status == JobStatus.Succeeded);
        var failed = jobs.Count(job => job.Status == JobStatus.Failed);
        return $"Last {jobs.Count} jobs: {succeeded} succeeded, {failed} failed";
    }
}
