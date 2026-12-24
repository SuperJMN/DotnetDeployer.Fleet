using DotnetDeployer.Fleet.GooApp.Design;
using FluentAssertions;
using Xunit;

namespace DotnetDeployer.Fleet.GooApp.Tests;

public class FullRedrawTests
{
    [Fact]
    public void Goo_still_has_the_members_it_reaches_for() =>
        FullRedraw.IsAvailable.Should().BeTrue("without them the black bars come back on the television");
}
