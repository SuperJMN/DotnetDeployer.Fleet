namespace DotnetDeployer.Fleet.GooDesktop.Session;

/// <summary>
/// One bar of a job's timeline. <see cref="Offset"/> and <see cref="Extent"/> are fractions of
/// the time the whole job spans, and <see cref="Depth"/> says how many phases contain this one.
/// </summary>
internal sealed record PhaseBar(JobPhase Phase, int Depth, double Offset, double Extent, TimeSpan Duration)
{
    public bool IsOpen => Phase.EndedAt is null;
}

internal static class PhaseTimeline
{
    /// <summary>Lays the phases out in the order they started. Open phases last until <paramref name="now"/>.</summary>
    public static IReadOnlyList<PhaseBar> Build(IEnumerable<JobPhase> phases, DateTimeOffset now)
    {
        // A phase that starts together with the ones it contains goes first.
        var ordered = phases
            .OrderBy(phase => phase.StartedAt)
            .ThenByDescending(phase => phase.EndedAt ?? DateTimeOffset.MaxValue)
            .ToList();
        if (ordered.Count == 0)
            return [];

        var start = ordered[0].StartedAt;
        var end = ordered.Max(EndOf);
        var total = Math.Max(1, (end - start).TotalMilliseconds);

        var containers = new Stack<JobPhase>();
        var bars = new List<PhaseBar>(ordered.Count);
        foreach (var phase in ordered)
        {
            while (containers.TryPeek(out var container) && !Contains(container, phase))
                containers.Pop();

            var duration = EndOf(phase) - phase.StartedAt;
            bars.Add(new PhaseBar(
                phase,
                containers.Count,
                (phase.StartedAt - start).TotalMilliseconds / total,
                duration.TotalMilliseconds / total,
                duration));
            containers.Push(phase);
        }

        return bars;

        DateTimeOffset EndOf(JobPhase phase)
        {
            var ending = phase.EndedAt ?? now;
            return ending < phase.StartedAt ? phase.StartedAt : ending;
        }
    }

    private static bool Contains(JobPhase outer, JobPhase inner)
    {
        if (outer.EndedAt is not { } outerEnd)
            return true;

        return inner.StartedAt < outerEnd && inner.EndedAt is { } innerEnd && innerEnd <= outerEnd;
    }
}
