namespace DotnetDeployer.Fleet.GooDesktop.Design;

/// <summary>
/// How far a running job is, against the time the coordinator expects it to take. It stops short
/// of the end because the estimate can be wrong, and stays empty when there is no estimate.
/// </summary>
internal static class FlightProgress
{
    private const double Ceiling = 0.97;

    public static double? Fraction(DeploymentJob job, DateTimeOffset now)
    {
        if (job.EstimatedDurationMs is not > 0 || job.StartedAt is not { } startedAt)
            return null;

        return Math.Clamp((now - startedAt).TotalMilliseconds / job.EstimatedDurationMs.Value, 0, Ceiling);
    }

    public static Blob Bar(DeploymentJob job)
    {
        var palette = Palette.Current;
        var fraction = Fraction(job, DateTimeOffset.UtcNow);
        return new Container
        {
            Height = 8,
            FlexShrink = 0,
            FlexDirection = FlexDirection.Row,
            Overflow = Overflow.Hidden,
            BorderRadius = 2,
            BackgroundColor = palette.Raised,
            Accessibility = new Accessibility
            {
                Role = AccessibilityRole.ProgressBar,
                Name = "Estimated progress",
                Value = fraction is null ? "No estimate" : $"{fraction:P0}"
            },
            Children =
            [
                new Container
                {
                    Width = Length.Percent((fraction ?? 0) * 100),
                    Height = 8,
                    FlexDirection = FlexDirection.Row,
                    Overflow = Overflow.Hidden,
                    Children = [Brand.Chequer(palette.Accent)]
                }
            ]
        };
    }
}
