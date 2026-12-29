using DotnetDeployer.Fleet.WorkerService.Git;

namespace DotnetDeployer.Fleet.Tests;

/// <summary>Every user can read job logs and errors, so Git must not leave credentials in them.</summary>
public sealed class GitCredentialsTests : IDisposable
{
    private readonly string root = Directory.CreateTempSubdirectory("fleet-git-credentials-").FullName;

    [Fact]
    public async Task A_failed_clone_reports_the_url_without_its_token()
    {
        var log = new List<string>();
        const string unreachable = "http://127.0.0.1:1/owner/app.git";

        var clone = () => GitHelper.CloneOrFetchAsync(unreachable, "master", Path.Combine(root, "app"),
            line => { log.Add(line); return Task.CompletedTask; }, gitToken: "ghp_secret");

        var error = (await clone.Should().ThrowAsync<InvalidOperationException>()).Which.Message;
        error.Should().Contain("http://***@127.0.0.1:1/owner/app.git");
        log.Append(error).Should().NotContain(line => line.Contains("ghp_secret"));
    }

    [Theory]
    [InlineData("Submodule 'lib' (https://x-access-token:ghp_x@github.com/o/lib.git) registered for path 'lib'",
        "Submodule 'lib' (https://***@github.com/o/lib.git) registered for path 'lib'")]
    [InlineData("https://ghp_x@github.com/o/a.git", "https://***@github.com/o/a.git")]
    [InlineData("https://github.com/o/a.git by jmn@example.test", "https://github.com/o/a.git by jmn@example.test")]
    [InlineData("git@github.com:o/a.git", "git@github.com:o/a.git")]
    public void Only_the_credentials_of_http_urls_are_hidden(string text, string expected) =>
        GitHelper.HideCredentials(text).Should().Be(expected);

    public void Dispose() => Directory.Delete(root, recursive: true);
}
