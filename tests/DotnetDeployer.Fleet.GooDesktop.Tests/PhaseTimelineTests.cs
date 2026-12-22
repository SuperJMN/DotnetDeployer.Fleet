using Xunit;
using DotnetDeployer.Fleet.Core.Domain;
using DotnetDeployer.Fleet.GooDesktop.Session;
using FluentAssertions;

namespace DotnetDeployer.Fleet.GooDesktop.Tests;

public class PhaseTimelineTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_job_without_phases_has_no_bars() =>
        PhaseTimeline.Build([], Start).Should().BeEmpty();

    [Fact]
    public void Consecutive_phases_share_the_width_by_duration()
    {
        var bars = PhaseTimeline.Build([Phase("build", 25, 100), Phase("clone", 0, 25)], Start.AddSeconds(500));

        bars.Select(bar => bar.Phase.Name).Should().Equal("clone", "build");
        bars.Select(bar => bar.Offset).Should().Equal(0, 0.25);
        bars.Select(bar => bar.Extent).Should().Equal(0.25, 0.75);
        bars.Select(bar => bar.Depth).Should().Equal(0, 0);
    }

    [Fact]
    public void Phases_inside_another_are_nested_under_it()
    {
        var bars = PhaseTimeline.Build(
            [Phase("version", 0, 10), Phase("deployer", 0, 60), Phase("package", 10, 60), Phase("push", 60, 80)],
            Start.AddSeconds(80));

        bars.Select(bar => (bar.Phase.Name, bar.Depth)).Should().Equal(("deployer", 0), ("version", 1), ("package", 1), ("push", 0));
    }

    [Fact]
    public void An_open_phase_lasts_until_now()
    {
        var bars = PhaseTimeline.Build([Phase("clone", 0, 10), Phase("build", 10, null)], Start.AddSeconds(40));

        bars[1].IsOpen.Should().BeTrue();
        bars[1].Duration.Should().Be(TimeSpan.FromSeconds(30));
        bars[1].Extent.Should().Be(0.75);
    }

    [Fact]
    public void A_worker_clock_ahead_of_ours_does_not_give_negative_durations()
    {
        var bars = PhaseTimeline.Build([Phase("clone", 5, null)], Start);

        bars.Single().Duration.Should().Be(TimeSpan.Zero);
        bars.Single().Extent.Should().Be(0);
    }

    private static JobPhase Phase(string name, int from, int? to) => new()
    {
        Name = name,
        StartedAt = Start.AddSeconds(from),
        EndedAt = to is null ? null : Start.AddSeconds(to.Value)
    };
}
