using DotnetDeployer.Fleet.Core.Domain;

namespace DotnetDeployer.Fleet.App.ViewModels;

/// <summary>How a <see cref="JobStatus"/> is shown: its text, its icon and its tone.</summary>
public static class JobStatusDisplay
{
    public static string Text(JobStatus status, NuGetVerificationStatus? nuGetVerification = null) => status switch
    {
        JobStatus.Queued => "Queued",
        JobStatus.Assigned => "Assigned",
        JobStatus.Running => "Running",
        JobStatus.Succeeded => nuGetVerification switch
        {
            NuGetVerificationStatus.Pending => "Succeeded · verifying NuGet",
            NuGetVerificationStatus.Verified => "Succeeded · NuGet verified",
            _ => "Succeeded"
        },
        JobStatus.Failed => "Failed",
        JobStatus.Cancelled => "Cancelled",
        JobStatus.AwaitingNuGetIndex => "Waiting for NuGet",
        _ => status.ToString()
    };

    public static string IconCode(JobStatus status, NuGetVerificationStatus? nuGetVerification) =>
        status == JobStatus.Succeeded && nuGetVerification == NuGetVerificationStatus.Verified
            ? "ph:seal-check-fill"
            : IconCode(status);

    public static string IconCode(JobStatus status) => status switch
    {
        JobStatus.Queued => "ph:clock-duotone",
        JobStatus.Assigned => "ph:user-switch-duotone",
        JobStatus.Running => "ph:rocket-launch-duotone",
        JobStatus.Succeeded => "ph:check-circle-fill",
        JobStatus.Failed => "ph:warning-circle-fill",
        JobStatus.Cancelled => "ph:prohibit-bold",
        JobStatus.AwaitingNuGetIndex => "ph:clock-duotone",
        _ => "ph:question-duotone"
    };

    public static Tone Tone(JobStatus status) => status switch
    {
        JobStatus.Assigned or JobStatus.Running or JobStatus.AwaitingNuGetIndex => ViewModels.Tone.Info,
        JobStatus.Succeeded => ViewModels.Tone.Success,
        JobStatus.Failed => ViewModels.Tone.Danger,
        JobStatus.Cancelled => ViewModels.Tone.Warning,
        _ => ViewModels.Tone.Neutral
    };

    /// <summary>True while the job still waits for, or is using, a worker or the NuGet feed.</summary>
    public static bool IsActive(JobStatus status) =>
        status is JobStatus.Queued or JobStatus.Assigned or JobStatus.Running or JobStatus.AwaitingNuGetIndex;
}
