using Xunit;
using DotnetDeployer.Fleet.GooDesktop.Session;
using FluentAssertions;

namespace DotnetDeployer.Fleet.GooDesktop.Tests;

public class PackageCatalogTests
{
    [Fact]
    public void Remembered_targets_are_restored_whatever_their_casing() =>
        PackageCatalog.Restore(["DEB:arm64", "apk:x64"]).Should().BeEquivalentTo("deb:arm64", "apk:x64");

    [Fact]
    public void Unknown_targets_are_forgotten_and_the_default_is_used() =>
        PackageCatalog.Restore(["snap:x64"]).Should().BeEquivalentTo(PackageCatalog.DefaultTarget);

    [Fact]
    public void The_default_target_is_offered() =>
        PackageCatalog.Platforms.SelectMany(platform => platform.Targets).Should().Contain(target => target.Key == PackageCatalog.DefaultTarget);

    [Fact]
    public void The_request_carries_the_format_and_architecture_of_each_selected_target()
    {
        var request = PackageCatalog.ToRequest(new HashSet<string> { "rpm:arm64", "dmg:x64" });

        request.Select(target => (target.Format, target.Architecture)).Should().Equal(("rpm", "arm64"), ("dmg", "x64"));
    }
}
