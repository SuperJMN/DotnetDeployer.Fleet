using DotnetDeployer.Fleet.Coordinator.Auth;
using DotnetDeployer.Fleet.Core.Api;
using DotnetDeployer.Fleet.Core.Domain;
using DotnetDeployer.Fleet.Core.Interfaces;
using DotnetDeployer.Fleet.Coordinator.Services;
using Microsoft.AspNetCore.Mvc;

namespace DotnetDeployer.Fleet.Coordinator.Endpoints;

public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/projects").RequireAuthorization();

        group.MapGet("/", GetAll).RequireAuthorization(AccessPolicies.User);
        group.MapGet("/{id:guid}", GetById);
        group.MapGet("/{id:guid}/icon", GetIcon);
        group.MapPut("/{id:guid}/icon", SetIcon).RequireAuthorization(AccessPolicies.Write);
        group.MapDelete("/{id:guid}/icon", ResetIcon).RequireAuthorization(AccessPolicies.Write);
        group.MapPost("/", Create).RequireAuthorization(AccessPolicies.Write);
        group.MapPut("/{id:guid}", Update).RequireAuthorization(AccessPolicies.Write);
        group.MapDelete("/{id:guid}", Delete).RequireAuthorization(AccessPolicies.Write);
        group.MapPost("/{id:guid}/deploy", EnqueueDeploy).RequireAuthorization(AccessPolicies.Write);
        group.MapPost("/{id:guid}/packages", EnqueuePackageBuild).RequireAuthorization(AccessPolicies.Write);
        group.MapGet("/{id:guid}/package-projects", GetPackageProjects);
        group.MapGet("/{id:guid}/jobs", GetJobsForProject);
        group.MapDelete("/{id:guid}/jobs/finished", DeleteFinishedJobs).RequireAuthorization(AccessPolicies.Write);
        group.MapGet("/{id:guid}/head", GetHead).RequireAuthorization(AccessPolicies.User);
        group.MapGet("/{id:guid}/preflight", GetPreflight).RequireAuthorization(AccessPolicies.User);
        group.MapGet("/{id:guid}/releases", GetReleases).RequireAuthorization(AccessPolicies.User);
    }

    internal static async Task<IResult> GetAll(IFleetStorage storage)
    {
        var projects = await storage.GetProjectsAsync();
        return Results.Ok(projects.Select(AccessPolicies.HideToken));
    }

    internal static async Task<IResult> GetById(Guid id, IFleetStorage storage, HttpContext httpContext)
    {
        var isWorker = AccessPolicies.IsWorker(httpContext.User);
        if (isWorker && !await AccessPolicies.IsWorkerWithJobAsync(httpContext.User, storage, id, httpContext.RequestAborted))
            return Results.Forbid();

        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        return Results.Ok(isWorker ? project : AccessPolicies.HideToken(project));
    }

    private static async Task<IResult> GetHead(
        Guid id,
        IFleetStorage storage,
        IGitCommitResolver commitResolver,
        HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        var sha = await commitResolver.ResolveLatestShaAsync(project.GitUrl, project.Branch, project.GitToken, httpContext.RequestAborted);
        return string.IsNullOrWhiteSpace(sha)
            ? Results.BadRequest(new { error = $"Could not resolve a complete Git commit SHA for branch '{project.Branch}'." })
            : Results.Ok(new ProjectHead(project.Branch, sha));
    }

    private static async Task<IResult> GetPreflight(
        Guid id,
        IFleetStorage storage,
        ProjectPreflight preflight,
        HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        try
        {
            return Results.Ok(await preflight.RunAsync(project, httpContext.RequestAborted));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    internal static async Task<IResult> GetReleases(
        Guid id,
        IFleetStorage storage,
        NuGetReleaseStore releases,
        HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        var snapshots = await releases.ListAsync(id, httpContext.RequestAborted);
        var jobs = await storage.GetJobsByProjectAsync(id);
        return Results.Ok(ProjectReleases.Build(snapshots, jobs));
    }

    private static async Task<IResult> GetIcon(Guid id, IFleetStorage storage, ProjectIconStore icons, HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        var icon = await icons.GetOrResolve(project, httpContext.RequestAborted);
        return icon is null
            ? Results.NotFound()
            : Results.File(icon.Bytes, icon.ContentType);
    }

    internal static async Task<IResult> Create([FromBody] CreateProjectRequest req, IFleetStorage storage)
    {
        var project = CreateProject(req);

        await storage.AddProjectAsync(project);
        return Results.Created($"/api/projects/{project.Id}", AccessPolicies.HideToken(project));
    }

    internal static async Task<IResult> Update(Guid id, [FromBody] UpdateProjectRequest req, IFleetStorage storage, ProjectIconStore icons)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        var oldGitUrl = project.GitUrl;
        var oldBranch = project.Branch;
        var oldGitToken = project.GitToken;

        ApplyUpdate(project, req);

        await storage.UpdateProjectAsync(project);
        if (!string.Equals(oldGitUrl, project.GitUrl, StringComparison.Ordinal)
            || !string.Equals(oldBranch, project.Branch, StringComparison.Ordinal)
            || !string.Equals(oldGitToken, project.GitToken, StringComparison.Ordinal))
        {
            await icons.InvalidateAuto(project.Id);
        }

        return Results.Ok(AccessPolicies.HideToken(project));
    }

    private static async Task<IResult> SetIcon(Guid id, IFleetStorage storage, ProjectIconStore icons, HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id, httpContext.RequestAborted);
        if (project is null)
            return Results.NotFound();

        if (!httpContext.Request.HasFormContentType)
            return Results.BadRequest(new { error = "Expected multipart/form-data with an icon field." });

        var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
        var file = form.Files.GetFile("icon");
        if (file is null)
            return Results.BadRequest(new { error = "Missing icon file." });
        if (file.Length <= 0 || file.Length > ProjectIconStore.MaxIconBytes)
            return Results.BadRequest(new { error = $"Icon must be between 1 byte and {ProjectIconStore.MaxIconBytes} bytes." });

        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, httpContext.RequestAborted);
        var icon = ProjectIconStore.FromBytes(buffer.ToArray(), file.FileName);
        if (icon is null)
            return Results.BadRequest(new { error = "Unsupported icon format. Use PNG, JPEG or ICO." });

        await icons.SetManual(id, icon, httpContext.RequestAborted);
        return Results.NoContent();
    }

    private static async Task<IResult> ResetIcon(Guid id, IFleetStorage storage, ProjectIconStore icons, HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id, httpContext.RequestAborted);
        if (project is null)
            return Results.NotFound();

        await icons.ClearManual(id, httpContext.RequestAborted);
        return Results.NoContent();
    }

    private static async Task<IResult> Delete(Guid id, IFleetStorage storage, ProjectIconStore icons)
    {
        await storage.DeleteProjectAsync(id);
        await icons.Invalidate(id);
        return Results.NoContent();
    }

    internal static async Task<IResult> EnqueueDeploy(
        Guid id,
        [FromBody] EnqueueDeployRequest? req,
        IFleetStorage storage,
        IGitCommitResolver commitResolver,
        JobAssignmentSignal signal,
        HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        string? sha = req?.CommitSha;
        if (!string.IsNullOrWhiteSpace(sha))
        {
            if (!GitCommitResolver.IsValidFullSha(sha))
                return Results.BadRequest(new { error = "Invalid Git commit SHA specified." });
            sha = sha.Trim();
        }
        else
        {
            sha = await commitResolver.ResolveLatestShaAsync(project.GitUrl, project.Branch, project.GitToken, httpContext.RequestAborted);
        }

        if (string.IsNullOrWhiteSpace(sha))
            return Results.BadRequest(new { error = $"Could not resolve a complete Git commit SHA for branch '{project.Branch}'." });

        // Reuse a deploy already in flight for the same commit, unless the caller forces a new one.
        var active = req?.Force == true
            ? null
            : (await storage.GetJobsByProjectAsync(id))
                .FirstOrDefault(j => j.Kind == JobKind.Deploy
                    && string.Equals(j.TriggerCommitSha, sha, StringComparison.OrdinalIgnoreCase)
                    && j.Status is (JobStatus.Queued or JobStatus.Assigned or JobStatus.Running or JobStatus.AwaitingNuGetIndex));
        if (active is not null)
            return Results.Ok(active);

        var job = new DeploymentJob
        {
            ProjectId = id,
            TriggerCommitSha = sha,
            IsAutoTriggered = false
        };

        await storage.AddJobAsync(job);
        signal.Notify();
        return Results.Created($"/api/jobs/{job.Id}", job);
    }

    internal static async Task<IResult> EnqueuePackageBuild(
        Guid id,
        [FromBody] PackageBuildRequest req,
        IFleetStorage storage,
        IGitCommitResolver commitResolver,
        JobAssignmentSignal signal,
        HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        string? sha = req.CommitSha;
        if (!string.IsNullOrWhiteSpace(sha))
        {
            if (!GitCommitResolver.IsValidFullSha(sha))
                return Results.BadRequest(new { error = "Invalid Git commit SHA specified." });
            sha = sha.Trim();
        }
        else
        {
            sha = await commitResolver.ResolveLatestShaAsync(project.GitUrl, project.Branch, project.GitToken, httpContext.RequestAborted);
        }

        if (string.IsNullOrWhiteSpace(sha))
            return Results.BadRequest(new { error = $"Could not resolve a complete Git commit SHA for branch '{project.Branch}'." });

        var targets = (req.Targets ?? [])
            .Where(t => !string.IsNullOrWhiteSpace(t.Format) && !string.IsNullOrWhiteSpace(t.Architecture))
            .Select(t => new PackageBuildTarget
            {
                Format = t.Format.Trim(),
                Architecture = t.Architecture.Trim()
            })
            .ToList();

        if (targets.Count == 0)
            return Results.BadRequest(new { error = "At least one package target is required." });

        var packageRequest = new PackageBuildRequest
        {
            PackageProject = string.IsNullOrWhiteSpace(req.PackageProject) ? null : req.PackageProject.Trim(),
            CommitSha = sha,
            Targets = targets
        };

        var job = new DeploymentJob
        {
            ProjectId = id,
            Kind = JobKind.PackageBuild,
            TriggerCommitSha = sha,
            IsAutoTriggered = false,
            PackageRequestJson = PackageBuildRequest.Serialize(packageRequest)
        };

        await storage.AddJobAsync(job);
        signal.Notify();
        return Results.Created($"/api/jobs/{job.Id}", job);
    }

    private static async Task<IResult> GetPackageProjects(
        Guid id,
        IFleetStorage storage,
        PackageProjectDiscovery discovery,
        HttpContext httpContext)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        try
        {
            var projects = await discovery.DiscoverPackageProjectsAsync(project, httpContext.RequestAborted);
            return Results.Ok(projects);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> GetJobsForProject(Guid id, IFleetStorage storage)
    {
        var jobs = await storage.GetJobsByProjectAsync(id);
        return Results.Ok(jobs);
    }

    private static async Task<IResult> DeleteFinishedJobs(
        Guid id,
        IFleetStorage storage,
        PackageArtifactStore artifacts)
    {
        var project = await storage.GetProjectAsync(id);
        if (project is null)
            return Results.NotFound();

        var terminal = new[] { JobStatus.Succeeded, JobStatus.Failed, JobStatus.Cancelled };
        var artifactJobs = (await storage.GetJobsByProjectAsync(id))
            .Where(job => job.Kind == JobKind.PackageBuild && terminal.Contains(job.Status))
            .ToList();

        var deleted = await storage.DeleteFinishedJobsAsync(id);

        foreach (var job in artifactJobs)
            await artifacts.DeleteAsync(job);

        return Results.Ok(new { deleted });
    }

    internal static Project CreateProject(CreateProjectRequest req) => new()
    {
        Name = req.Name,
        GitUrl = req.GitUrl,
        Branch = req.Branch,
        PollingIntervalMinutes = req.PollingIntervalMinutes,
        GitToken = string.IsNullOrWhiteSpace(req.GitToken) ? null : req.GitToken,
        RunTestsBeforeDeploy = req.RunTestsBeforeDeploy ?? true,
        ExpectedPackageIds = req.ExpectedPackageIds?
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .ToList() ?? []
    };

    internal static void ApplyUpdate(Project project, UpdateProjectRequest req)
    {
        project.Name = req.Name ?? project.Name;
        project.GitUrl = req.GitUrl ?? project.GitUrl;
        project.Branch = req.Branch ?? project.Branch;
        if (req.PollingIntervalMinutes.HasValue)
            project.PollingIntervalMinutes = req.PollingIntervalMinutes.Value;
        if (req.GitToken is not null)
            project.GitToken = string.IsNullOrWhiteSpace(req.GitToken) ? null : req.GitToken;
        if (req.RunTestsBeforeDeploy.HasValue)
            project.RunTestsBeforeDeploy = req.RunTestsBeforeDeploy.Value;
        if (req.ExpectedPackageIds is not null)
        {
            project.ExpectedPackageIds = req.ExpectedPackageIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .ToList();
        }
    }

    public record EnqueueDeployRequest(string? CommitSha = null, bool Force = false);

    public record CreateProjectRequest(
        string Name,
        string GitUrl,
        string Branch = "main",
        int PollingIntervalMinutes = 0,
        string? GitToken = null,
        bool? RunTestsBeforeDeploy = null,
        List<string>? ExpectedPackageIds = null);

    public record UpdateProjectRequest(
        string? Name,
        string? GitUrl,
        string? Branch,
        int? PollingIntervalMinutes,
        string? GitToken = null,
        bool? RunTestsBeforeDeploy = null,
        List<string>? ExpectedPackageIds = null);
}
