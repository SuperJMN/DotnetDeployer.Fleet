namespace DotnetDeployer.Fleet.WorkerService.Execution;

internal sealed record RootSolution(string Path, string Reason);

internal static class SolutionDiscovery
{
    private const string OptOutLabel = "Run solution tests before deployment";

    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".godot", "bin", "obj", "node_modules", "android", "build"
    };

    /// <summary>
    /// Picks the repository's root solution with the same preference as DotnetDeployer:
    /// a single <c>.slnx</c> wins (even next to a <c>.sln</c> during migration), otherwise a
    /// single <c>.sln</c>. Anything else is ambiguous and fails with every candidate listed.
    /// </summary>
    internal static RootSolution Discover(string repositoryRoot)
    {
        var solution = TryDiscover(repositoryRoot);
        if (solution is not null)
            return solution;

        throw new InvalidOperationException(
            $"Expected exactly one .slnx or .sln file in repository root '{repositoryRoot}', " +
            $"but found 0. Candidates: (none). " +
            $"Keep a single .slnx (or a single .sln) in the repository root or disable '{OptOutLabel}' for this project.");
    }

    /// <summary>
    /// Returns the single root solution when present, <c>null</c> when the repository root
    /// has no solution file, or throws when multiple solutions make discovery ambiguous.
    /// </summary>
    internal static RootSolution? TryDiscover(string repositoryRoot)
    {
        var candidates = Directory.EnumerateFiles(repositoryRoot, "*", SearchOption.TopDirectoryOnly)
            .Where(path => HasExtension(path, ".slnx") || HasExtension(path, ".sln"))
            .OrderBy(path => System.IO.Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .ToList();
        var slnx = candidates.Where(path => HasExtension(path, ".slnx")).ToList();
        var sln = candidates.Where(path => HasExtension(path, ".sln")).ToList();

        if (slnx.Count == 1)
            return new RootSolution(slnx[0], sln.Count == 0
                ? "only solution in the repository root"
                : $".slnx preferred over {string.Join(", ", sln.Select(System.IO.Path.GetFileName))}");

        if (slnx.Count == 0 && sln.Count == 1)
            return new RootSolution(sln[0], "only solution in the repository root");

        if (candidates.Count == 0)
            return null;

        var candidateList = string.Join(", ", candidates.Select(System.IO.Path.GetFileName));
        var expectation = slnx.Count > 1
            ? "Expected at most one .slnx file"
            : "Expected exactly one .slnx or .sln file";

        throw new InvalidOperationException(
            $"{expectation} in repository root '{repositoryRoot}', " +
            $"but found {candidates.Count}. Candidates: {candidateList}. " +
            $"Keep a single .slnx (or a single .sln) in the repository root or disable '{OptOutLabel}' for this project.");
    }

    internal static bool HasGodotProject(string repositoryRoot)
    {
        if (!Directory.Exists(repositoryRoot))
            return false;

        var pending = new Stack<string>();
        pending.Push(repositoryRoot);

        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            if (File.Exists(Path.Combine(dir, "project.godot")))
                return true;

            IEnumerable<string> children;
            try
            {
                children = Directory.EnumerateDirectories(dir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (var child in children)
            {
                if (!IgnoredDirectories.Contains(Path.GetFileName(child)))
                    pending.Push(child);
            }
        }

        return false;
    }

    internal static string DiscoverRootSolution(string repositoryRoot) => Discover(repositoryRoot).Path;

    private static bool HasExtension(string path, string extension) =>
        System.IO.Path.GetExtension(path).Equals(extension, StringComparison.OrdinalIgnoreCase);
}
