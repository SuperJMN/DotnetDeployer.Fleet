using System.Text.RegularExpressions;

namespace DotnetDeployer.Fleet.Tests;

public sealed class IconAssetsTests
{
    [Fact]
    public void Every_icon_the_app_names_ships_with_it()
    {
        var app = AppDirectory();
        var names = Directory.EnumerateFiles(app, "*.*", SearchOption.AllDirectories)
            .Where(file => file.EndsWith(".cs") || file.EndsWith(".axaml"))
            .Where(file => !Path.GetRelativePath(app, file).StartsWith("obj") && !Path.GetRelativePath(app, file).StartsWith("bin"))
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), "ph:([a-z-]+)").Select(match => match.Groups[1].Value))
            .Distinct()
            .ToList();

        names.Should().NotBeEmpty();
        names.Where(name => !File.Exists(Path.Combine(app, "Assets", "Icons", $"{name}.svg"))).Should().BeEmpty();
    }

    private static string AppDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var path = Path.Combine(directory.FullName, "src", "DotnetDeployer.Fleet.App");
            if (Directory.Exists(path))
                return path;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not find the app's source folder from the test output directory.");
    }
}
