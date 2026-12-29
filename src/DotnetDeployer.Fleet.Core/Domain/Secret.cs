namespace DotnetDeployer.Fleet.Core.Domain;

public class Secret
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Environment variable name, e.g. GITHUB_TOKEN.</summary>
    public string Name { get; set; } = "";

    /// <summary>Only the worker running a job that uses the secret receives it; every other API answer leaves it empty.</summary>
    public string Value { get; set; } = "";

    /// <summary>Null means the secret is global (shared across all projects).</summary>
    public Guid? ProjectId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
