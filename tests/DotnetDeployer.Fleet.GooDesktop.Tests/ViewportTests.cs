using Xunit;
using DotnetDeployer.Fleet.GooDesktop.Design;
using FluentAssertions;

namespace DotnetDeployer.Fleet.GooDesktop.Tests;

public class ViewportTests
{
    [Theory]
    [InlineData(412, true, false, 380)]
    [InlineData(759, true, false, 727)]
    [InlineData(760, false, false, 640)]
    [InlineData(960, false, false, 840)]
    [InlineData(980, false, true, 712)]
    [InlineData(1240, false, true, 972)]
    public void Navigation_depends_on_the_width_and_leaves_the_rest_to_the_page(double width, bool isCompact, bool hasLabelledRail, double contentWidth)
    {
        var viewport = new Viewport(width, 800);

        viewport.IsCompact.Should().Be(isCompact);
        viewport.HasLabelledRail.Should().Be(hasLabelledRail);
        viewport.ContentWidth.Should().Be(contentWidth);
    }

    [Theory]
    [InlineData(412, true, true)]
    [InlineData(540, true, false)]
    [InlineData(800, false, false)]
    public void Height_decides_how_much_is_stacked(double height, bool isShort, bool isTiny)
    {
        var viewport = new Viewport(960, height);

        viewport.IsShort.Should().Be(isShort);
        viewport.IsTiny.Should().Be(isTiny);
    }
}
