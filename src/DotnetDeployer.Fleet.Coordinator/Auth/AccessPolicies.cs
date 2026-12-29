using System.Security.Claims;
using DotnetDeployer.Fleet.Core.Domain;
using DotnetDeployer.Fleet.Core.Interfaces;

namespace DotnetDeployer.Fleet.Coordinator.Auth;

/// <summary>
/// Authorization policies that separate reading from changing. Readers (agents with a read-only
/// token) can query everything; only admins and operators can change state. Secret values and Git
/// tokens are write-only for all of them: the API returns them only to the worker whose job needs them.
/// </summary>
public static class AccessPolicies
{
    /// <summary>Deploy, cancel, create, update or delete. Admins and operators.</summary>
    public const string Write = "Write";

    /// <summary>Any person or agent (not a worker): admins, operators and readers.</summary>
    public const string User = "User";

    /// <summary>
    /// Whether the caller is a worker that holds an unfinished job, of <paramref name="projectId"/> when given.
    /// Only such a worker may read the secrets and the Git token its job needs.
    /// </summary>
    public static async Task<bool> IsWorkerWithJobAsync(
        ClaimsPrincipal principal, IFleetStorage storage, Guid? projectId = null, CancellationToken ct = default)
    {
        if (!IsWorker(principal) || !Guid.TryParse(principal.FindFirst("worker_id")?.Value, out var workerId))
            return false;

        var jobs = await storage.GetActiveJobsForWorkerAsync(workerId, ct);
        return jobs.Any(job => projectId is null || job.ProjectId == projectId);
    }

    public static bool IsWorker(ClaimsPrincipal principal) => principal.IsInRole("Worker");

    /// <summary>Replaces the Git token with whether there is one.</summary>
    public static Project HideToken(Project project)
    {
        var hasToken = project.HasGitToken;
        project.GitToken = null;
        project.HasGitToken = hasToken;
        return project;
    }

    /// <summary>Removes the value; name and scope stay visible.</summary>
    public static Secret HideValue(Secret secret)
    {
        secret.Value = "";
        return secret;
    }
}
