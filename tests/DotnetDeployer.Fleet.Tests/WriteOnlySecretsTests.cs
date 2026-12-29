using System.Security.Claims;
using DotnetDeployer.Fleet.Coordinator.Data;
using DotnetDeployer.Fleet.Coordinator.Endpoints;
using DotnetDeployer.Fleet.Coordinator.Services;
using DotnetDeployer.Fleet.Core.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace DotnetDeployer.Fleet.Tests;

/// <summary>Secret values and Git tokens go only to the worker whose job needs them.</summary>
public sealed class WriteOnlySecretsTests : IDisposable
{
    private readonly string dbPath = Path.Combine(Path.GetTempPath(), $"fleet-write-only-{Guid.NewGuid():N}.db");
    private readonly EfFleetStorage storage;

    public WriteOnlySecretsTests()
    {
        var options = new DbContextOptionsBuilder<FleetDbContext>().UseSqlite($"Data Source={dbPath}").Options;
        using (var db = new FleetDbContext(options))
            db.Database.EnsureCreated();
        storage = new EfFleetStorage(new Factory(options), new CapabilityWorkerSelector());
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Operator")]
    [InlineData("Reader")]
    public async Task Users_learn_that_a_project_has_a_token_but_never_read_it(string role)
    {
        var project = await AProjectWithToken();

        var one = ValueOf<Project>(await ProjectEndpoints.GetById(project.Id, storage, As(role)));
        var all = ValueOf<IEnumerable<Project>>(await ProjectEndpoints.GetAll(storage)).ToList();

        all.Append(one).Should().OnlyContain(p => p.GitToken == null && p.HasGitToken);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Operator")]
    [InlineData("Reader")]
    public async Task Users_read_secret_names_but_never_values(string role)
    {
        var project = await AProjectWithToken();
        await storage.AddSecretAsync(new Secret { Name = "NUGET_API_KEY", Value = "global" });
        await storage.AddSecretAsync(new Secret { Name = "SIGNING_KEY", Value = "scoped", ProjectId = project.Id });

        var globals = ValueOf<IEnumerable<Secret>>(await SecretEndpoints.GetGlobals(storage, As(role)));
        var scoped = ValueOf<IEnumerable<Secret>>(await SecretEndpoints.GetByProject(project.Id, storage, As(role)));

        globals.Concat(scoped).Select(s => (s.Name, s.Value)).Should().Equal(("NUGET_API_KEY", ""), ("SIGNING_KEY", ""));
    }

    [Theory]
    [InlineData(JobStatus.Assigned)]
    [InlineData(JobStatus.Running)]
    public async Task A_worker_reads_the_token_and_secrets_of_the_project_whose_job_it_holds(JobStatus status)
    {
        var project = await AProjectWithToken();
        await storage.AddSecretAsync(new Secret { Name = "NUGET_API_KEY", Value = "global" });
        await storage.AddSecretAsync(new Secret { Name = "SIGNING_KEY", Value = "scoped", ProjectId = project.Id });
        var worker = AsWorker(await AJobFor(project, status));

        var read = ValueOf<Project>(await ProjectEndpoints.GetById(project.Id, storage, worker));
        var globals = ValueOf<IEnumerable<Secret>>(await SecretEndpoints.GetGlobals(storage, worker));
        var scoped = ValueOf<IEnumerable<Secret>>(await SecretEndpoints.GetByProject(project.Id, storage, worker));

        read.GitToken.Should().Be("ghp_x");
        globals.Concat(scoped).Select(s => s.Value).Should().Equal("global", "scoped");
    }

    [Fact]
    public async Task A_worker_cannot_read_another_project_than_its_jobs()
    {
        var mine = await AProjectWithToken();
        var other = await AProjectWithToken();
        var worker = AsWorker(await AJobFor(mine, JobStatus.Running));

        (await ProjectEndpoints.GetById(other.Id, storage, worker)).Should().BeOfType<ForbidHttpResult>();
        (await SecretEndpoints.GetByProject(other.Id, storage, worker)).Should().BeOfType<ForbidHttpResult>();
    }

    [Fact]
    public async Task A_worker_loses_access_when_its_job_finishes()
    {
        var project = await AProjectWithToken();
        var worker = AsWorker(await AJobFor(project, JobStatus.Succeeded));

        (await ProjectEndpoints.GetById(project.Id, storage, worker)).Should().BeOfType<ForbidHttpResult>();
        (await SecretEndpoints.GetGlobals(storage, worker)).Should().BeOfType<ForbidHttpResult>();
        (await SecretEndpoints.GetByProject(project.Id, storage, worker)).Should().BeOfType<ForbidHttpResult>();
    }

    [Theory]
    [InlineData(null, "old")]
    [InlineData("", "old")]
    [InlineData("new", "new")]
    public async Task Updating_a_secret_replaces_its_value_only_when_given_one(string? sent, string stored)
    {
        var project = await AProjectWithToken();
        var global = new Secret { Name = "NUGET_API_KEY", Value = "old" };
        var scoped = new Secret { Name = "SIGNING_KEY", Value = "old", ProjectId = project.Id };
        await storage.AddSecretAsync(global);
        await storage.AddSecretAsync(scoped);
        var update = new SecretEndpoints.UpdateSecretRequest("RENAMED", sent);

        var answers = new[]
        {
            ValueOf<Secret>(await SecretEndpoints.UpdateGlobal(global.Id, update, storage)),
            ValueOf<Secret>(await SecretEndpoints.UpdateForProject(project.Id, scoped.Id, update, storage))
        };

        answers.Should().OnlyContain(s => s.Value == "");
        new[] { await storage.GetSecretAsync(global.Id), await storage.GetSecretAsync(scoped.Id) }
            .Should().OnlyContain(s => s!.Name == "RENAMED" && s.Value == stored);
    }

    [Fact]
    public async Task Creating_a_project_or_a_secret_stores_what_was_sent_without_echoing_it()
    {
        var project = ValueOf<Project>(await ProjectEndpoints.Create(
            new ProjectEndpoints.CreateProjectRequest("app", "https://example.test/app.git", GitToken: "ghp_x"), storage));
        var secret = ValueOf<Secret>(await SecretEndpoints.CreateGlobal(new SecretEndpoints.SecretRequest("KEY", "v"), storage));
        var scoped = ValueOf<Secret>(await SecretEndpoints.CreateForProject(project.Id, new SecretEndpoints.SecretRequest("KEY", "w"), storage));

        project.GitToken.Should().BeNull();
        project.HasGitToken.Should().BeTrue();
        secret.Value.Should().BeEmpty();
        scoped.Value.Should().BeEmpty();
        (await storage.GetProjectAsync(project.Id))!.GitToken.Should().Be("ghp_x");
        (await storage.GetSecretAsync(secret.Id))!.Value.Should().Be("v");
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(dbPath);
    }

    private static T ValueOf<T>(IResult result) => (T)((IValueHttpResult)result).Value!;

    private static DefaultHttpContext As(string role, params Claim[] claims) =>
        new() { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role), .. claims], "test")) };

    private static DefaultHttpContext AsWorker(Guid workerId) => As("Worker", new Claim("worker_id", workerId.ToString()));

    private async Task<Project> AProjectWithToken()
    {
        var project = new Project { Name = "app", GitUrl = "https://example.test/app.git", GitToken = "ghp_x" };
        await storage.AddProjectAsync(project);
        return project;
    }

    private async Task<Guid> AJobFor(Project project, JobStatus status)
    {
        var workerId = Guid.NewGuid();
        await storage.AddJobAsync(new DeploymentJob { ProjectId = project.Id, Status = status, WorkerId = workerId });
        return workerId;
    }

    private sealed class Factory(DbContextOptions<FleetDbContext> options) : IDbContextFactory<FleetDbContext>
    {
        public FleetDbContext CreateDbContext() => new(options);
    }
}
