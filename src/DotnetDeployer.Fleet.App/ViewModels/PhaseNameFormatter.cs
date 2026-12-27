namespace DotnetDeployer.Fleet.App.ViewModels;

/// <summary>
/// Maps a phase id (e.g. <c>package.generate.deb.x64</c>) to a human label
/// (e.g. "Package · deb · x64"). Keeps the UI readable without forcing
/// the backend to localise.
/// </summary>
internal static class PhaseNameFormatter
{
    public static string Format(string name)
    {
        return name switch
        {
            "worker.git.clone" => "Cloning repository",
            "worker.solution.build" => "Building solution",
            "worker.solution.test" => "Running solution tests",
            "worker.deployer.invoke" => "Running DotnetDeployer",
            "worker.deployer.github" => "Publishing GitHub release",
            "worker.deployer.pack" => "Preparing release packages",
            "worker.inventory.verify" => "Verifying package inventory",
            "worker.nuget.push" => "Publishing NuGet packages",
            "worker.artifacts.upload" => "Uploading package artifacts",
            "version.resolve" => "Resolving version",
            "workload.restore" => "Restoring workloads",
            "android.prereqs" => "Installing Android prerequisites",
            "godot.prereqs" => "Installing Godot prerequisites",
            "godot.before_export" => "Running pre-export hooks",
            "godot.import" => "Importing Godot assets",
            "nuget.deploy" => "Publishing to NuGet",
            "nuget.pack" => "Packing NuGet",
            "nuget.push" => "Pushing NuGet",
            "github.deploy" => "Publishing to GitHub Releases",
            "github.pages.deploy" => "Publishing to GitHub Pages",
            "microsoft.store.deploy" => "Submitting to the Microsoft Store",
            "microsoft.store.upload" => "Uploading to the Microsoft Store",
            "microsoft.store.commit" => "Waiting for the Microsoft Store",
            "github.release.create" => "Creating GitHub release",
            "github.release.upload" => "Uploading release asset",
            _ when name.StartsWith("package.export.godot.") =>
                "Exporting Godot · " + name["package.export.godot.".Length..].Replace('.', ' '),
            _ when name.StartsWith("package.generate.") =>
                "Packaging · " + name["package.generate.".Length..].Replace('.', ' '),
            _ => name
        };
    }
}
