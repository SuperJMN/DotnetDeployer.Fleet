using Xunit;
using DotnetDeployer.Fleet.Core.Domain;
using DotnetDeployer.Fleet.GooDesktop.Design;
using FluentAssertions;

namespace DotnetDeployer.Fleet.GooDesktop.Tests;

public class FlightProgressTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Progress_is_the_elapsed_part_of_the_estimate() =>
        FlightProgress.Fraction(Job(200_000), Start.AddSeconds(50)).Should().Be(0.25);

    [Fact]
    public void A_job_slower_than_its_estimate_never_looks_finished() =>
        FlightProgress.Fraction(Job(60_000), Start.AddMinutes(10)).Should().BeLessThan(1);

    [Fact]
    public void Without_an_estimate_there_is_no_progress() =>
        FlightProgress.Fraction(Job(null), Start.AddMinutes(10)).Should().BeNull();

    private static DeploymentJob Job(long? estimate) => new() { StartedAt = Start, EstimatedDurationMs = estimate };
}
