using DotnetDeployer.Fleet.GooApp.Design;
using FluentAssertions;
using Xunit;

namespace DotnetDeployer.Fleet.GooApp.Tests;

public class TileRedrawTests
{
    [Fact]
    public void Goo_still_has_what_it_replaces() =>
        TileRedraw.IsAvailable.Should().BeTrue("without it the black bars come back on the television");

    [Theory]
    [InlineData(33, 40, 10, 10, 32, 32, 32, 32)]
    [InlineData(64, 64, 32, 32, 64, 64, 32, 32)]
    [InlineData(1900, 1070, 20, 10, 1888, 1056, 32, 24)]
    [InlineData(0, 0, 1, 1, 0, 0, 32, 32)]
    public void Areas_grow_to_whole_tiles_within_the_window(int x, int y, int width, int height, int left, int top, int grownWidth, int grownHeight) =>
        TileRedraw.ToTiles(new(x, y, width, height), 1920, 1080).Should().Be(new TileRedraw.Area(left, top, grownWidth, grownHeight));

    [Fact]
    public void Areas_stay_as_they_are_without_a_window_size() =>
        TileRedraw.ToTiles(new(33, 40, 10, 10), 0, 0).Should().Be(new TileRedraw.Area(33, 40, 10, 10));
}
