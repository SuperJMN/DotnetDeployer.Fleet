namespace DotnetDeployer.Fleet.GooDesktop.Session;

/// <summary>What can be done to projects and jobs from several pages, confirmations included.</summary>
internal static class JobActions
{
    private static readonly JobStatus[] FinishedStatuses = [JobStatus.Succeeded, JobStatus.Failed, JobStatus.Cancelled];

    public static bool IsCancelable(DeploymentJob job) =>
        JobStatusDisplay.IsActive(job.Status) && job.CancellationRequestedAt is null;

    /// <summary>Deploying publishes and cannot be taken back, so it always asks first.</summary>
    public static void ConfirmDeploy(this FleetSession session, Project project)
    {
        var commit = JobNaming.ShortSha(project.LastPolledCommitSha) is { } sha
            ? $"the latest commit on {project.Branch} (last seen: {sha})"
            : $"the latest commit on {project.Branch}";

        session.Confirm(
            "Queue deploy?",
            $"This deploys \"{project.Name}\" from {commit} and publishes it to every target enabled in its deployer.yaml, such as NuGet and GitHub Releases. Published packages and releases cannot be taken back.",
            "Queue Deploy",
            () => session.Try("Cannot queue deploy", async () =>
            {
                var queued = await session.Client.EnqueueDeployAsync(project.Id, null, force: false);
                await session.Refresh();
                session.Go(new JobRoute(queued.Job.Id, new ProjectRoute(project.Id)));
            }));
    }

    public static void ConfirmClearJobs(this FleetSession session, Project? project)
    {
        var finished = (session.Jobs.Value ?? [])
            .Count(job => (project is null || job.ProjectId == project.Id) && FinishedStatuses.Contains(job.Status));
        if (finished == 0)
        {
            session.Inform("Nothing to clear", "There are no finished jobs to clear.");
            return;
        }

        var jobs = finished == 1 ? "1 finished job" : $"{finished} finished jobs";
        var scope = project is null ? "from all projects" : $"from {project.Name}";
        session.Confirm(
            "Clear jobs?",
            $"This deletes {jobs} {scope}, along with their logs. Jobs that are queued or still running are not touched.",
            "Clear Jobs",
            () => session.Try("Cannot clear jobs", async () =>
            {
                var deleted = project is null
                    ? await session.Client.DeleteFinishedJobsAsync()
                    : await session.Client.DeleteFinishedProjectJobsAsync(project.Id);
                await session.Refresh();
                session.Notify(deleted == 1 ? "Cleared 1 job" : $"Cleared {deleted} jobs");
            }));
    }

    public static void ConfirmDelete(this FleetSession session, Project project) =>
        session.Confirm(
            "Delete project?",
            $"Delete the project \"{project.Name}\"? This cannot be undone.",
            "Delete",
            () => session.Try("Cannot delete project", async () =>
            {
                await session.Client.DeleteProjectAsync(project.Id);
                session.Go(new SectionRoute(Section.Projects));
                await session.Refresh();
            }));

    public static void EditProject(this FleetSession session, Project? project) =>
        session.Show(() => Cell.Mount(() => new ProjectForm(session, project), "project-form"));

    public static void QueueBuild(this FleetSession session, Project project) =>
        session.Show(() => Cell.Mount(() => new BuildForm(session, project), "build-form"));
}
