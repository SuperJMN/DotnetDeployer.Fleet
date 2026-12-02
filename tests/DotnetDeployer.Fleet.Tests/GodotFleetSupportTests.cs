using System.Diagnostics;
using DotnetDeployer.Fleet.App.ViewModels;
using DotnetDeployer.Fleet.Coordinator.Services;
using DotnetDeployer.Fleet.Core.Api;
using DotnetDeployer.Fleet.Core.Domain;
using DotnetDeployer.Fleet.WorkerService.Execution;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace DotnetDeployer.Fleet.Tests;

public sealed class GodotFleetSupportTests : IDisposable
{
    private readonly string tempRoot = Path.Combine(Path.GetTempPath(), $"fleet-godot-{Guid.NewGuid():N}");

    public GodotFleetSupportTests()
    {
        Directory.CreateDirectory(tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempRoot))
            Directory.Delete(tempRoot, recursive: true);
    }

    [Fact]
    public async Task SolutionBuildRunner_prepares_toolchains_and_skips_dotnet_build_for_godot_repo_without_solution()
    {
        var repo = Directory.CreateDirectory(Path.Combine(tempRoot, "tanky")).FullName;
        await File.WriteAllTextAsync(Path.Combine(repo, "project.godot"), "[application]\nconfig/name=\"Tanky\"\n");
        var runner = new RecordingProcessRunner();
        var lines = new List<string>();

        var result = await SolutionBuildRunner.RunAsync(
            repo,
            line => { lines.Add(line); return Task.CompletedTask; },
            envVars: null,
            scrubKeys: null,
            runner);

        result.Success.Should().BeTrue();
        runner.Commands.Should().ContainSingle();
        runner.Commands[0].Arguments.Take(4).Should().Equal("dnx", "dotnetdeployer.tool", "-y", "prepare");
        lines.Should().Contain(line => line.Contains("skipping dotnet build", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SolutionTestRunner_skips_dotnet_test_for_godot_repo_without_solution()
    {
        var repo = Directory.CreateDirectory(Path.Combine(tempRoot, "tanky-test")).FullName;
        await File.WriteAllTextAsync(Path.Combine(repo, "project.godot"), "[application]\nconfig/name=\"Tanky\"\n");
        var runner = new RecordingProcessRunner();

        var result = await SolutionTestRunner.RunAsync(
            repo,
            _ => Task.CompletedTask,
            envVars: null,
            scrubKeys: null,
            runner);

        result.Success.Should().BeTrue();
        runner.Commands.Should().BeEmpty();
    }

    [Fact]
    public void ProjectPreflight_accepts_godot_repo_without_root_solution_and_detects_android_requirement()
    {
        var repo = Directory.CreateDirectory(Path.Combine(tempRoot, "preflight-godot")).FullName;
        File.WriteAllText(Path.Combine(repo, "project.godot"), "[application]\nconfig/name=\"Tanky\"\n");
        File.WriteAllText(Path.Combine(repo, "deployer.yaml"), """
            version: 1
            godot:
              version: "4.5.2"
            github:
              enabled: true
              owner: SuperJMN
              repo: Tanky
              token:
                from: env
                name: GITHUB_TOKEN
              packages:
                - project: project.godot
                  formats:
                    - type: appimage
                      arch: [x64]
                    - type: apk
            """);

        var worker = new Worker
        {
            Name = "Peach",
            Status = WorkerStatus.Online,
            Environment = new WorkerEnvironment { AndroidSdkPath = "/android", JavaHome = "/jdk" }
        };

        var report = ProjectPreflight.Inspect(repo, new Project { Name = "Tanky" }, ["GITHUB_TOKEN"], [worker]);

        report.Passed.Should().BeTrue();
        report.Checks.Should().Contain(c => c.Name == "solution" && c.Severity == PreflightSeverity.Ok && c.Message.Contains("Godot"));
        report.Requirements.Should().Equal("android");
    }

    [Fact]
    public async Task ProjectIconStore_resolves_icon_from_godot_project_and_rejects_paths_outside_checkout()
    {
        var checkout = Directory.CreateDirectory(Path.Combine(tempRoot, "icon-checkout")).FullName;
        var gameDir = Directory.CreateDirectory(Path.Combine(checkout, "src", "Game")).FullName;
        var assetsDir = Directory.CreateDirectory(Path.Combine(gameDir, "Assets")).FullName;
        var expectedIcon = new byte[] { 137, 80, 78, 71 };
        await File.WriteAllBytesAsync(Path.Combine(assetsDir, "icon.png"), expectedIcon);
        await File.WriteAllTextAsync(Path.Combine(gameDir, "project.godot"), """
            config_version=5

            [application]
            config/name="SuppaBattle Arena"
            config/icon="res://Assets/icon.png"
            """);
        await File.WriteAllTextAsync(Path.Combine(checkout, "deployer.yaml"), """
            version: 1
            github:
              enabled: true
              packages:
                - project: src/Game/project.godot
                  formats:
                    - type: appimage
            """);

        var store = new ProjectIconStore(
            Path.Combine(tempRoot, "icon-cache"),
            NullLogger<ProjectIconStore>.Instance);

        var icon = await store.ResolveFromCheckout(new Project { Name = "Arena" }, checkout, CancellationToken.None);

        icon.Should().NotBeNull();
        icon!.Bytes.Should().Equal(expectedIcon);
        icon.ContentType.Should().Be("image/png");

        // Ensure path traversal outside the checkout is rejected
        var outsideFile = Path.Combine(tempRoot, "secret.png");
        await File.WriteAllBytesAsync(outsideFile, [1, 2, 3]);
        await File.WriteAllTextAsync(Path.Combine(gameDir, "project.godot"), """
            [application]
            config/icon="res://../../../secret.png"
            """);

        var escaped = await store.ResolveFromCheckout(new Project { Name = "Arena" }, checkout, CancellationToken.None);
        escaped.Should().BeNull();
    }

    [Fact]
    public void JobDetailViewModel_formats_godot_phase_names()
    {
        JobDetailViewModel.FormatPhaseName("godot.prereqs").Should().Be("Installing Godot prerequisites");
        JobDetailViewModel.FormatPhaseName("godot.before_export").Should().Be("Running pre-export hooks");
        JobDetailViewModel.FormatPhaseName("godot.import").Should().Be("Importing Godot assets");
        JobDetailViewModel.FormatPhaseName("package.export.godot.linux.x64").Should().Be("Exporting Godot · linux x64");
    }

    private sealed class RecordingProcessRunner : IStreamingProcessRunner
    {
        public List<RecordedCommand> Commands { get; } = [];

        public Task<int> RunAsync(ProcessStartInfo startInfo, Func<string, Task> onLine, CancellationToken ct)
        {
            Commands.Add(new RecordedCommand(startInfo.FileName, startInfo.ArgumentList.ToList()));
            return Task.FromResult(0);
        }
    }

    private sealed record RecordedCommand(string FileName, IReadOnlyList<string> Arguments);
}
