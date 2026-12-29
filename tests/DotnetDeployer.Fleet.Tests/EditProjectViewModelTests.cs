using System.Net;
using System.Reactive.Linq;
using System.Text.Json;
using DotnetDeployer.Fleet.Api.Client;
using DotnetDeployer.Fleet.App.ViewModels;
using DotnetDeployer.Fleet.Core.Domain;
using Zafiro.UI.Navigation;
using ReactiveUI.Builder;

namespace DotnetDeployer.Fleet.Tests;

public sealed class EditProjectViewModelTests
{
    static EditProjectViewModelTests()
    {
        RxAppBuilder.CreateReactiveUIBuilder()
            .WithCoreServices()
            .BuildApp();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Loads_persisted_solution_test_setting(bool runTestsBeforeDeploy)
    {
        var project = new Project { RunTestsBeforeDeploy = runTestsBeforeDeploy };
        var client = new FleetApiClient(new HttpClientHandler(), new HttpClientHandler());

        var vm = new EditProjectViewModel(project, client);

        vm.RunTestsBeforeDeploy.Should().Be(runTestsBeforeDeploy);
    }

    [Fact]
    public void Loads_persisted_expected_package_ids()
    {
        var project = new Project
        {
            ExpectedPackageIds = ["Pkg.A", "Pkg.B"]
        };
        var client = new FleetApiClient(new HttpClientHandler(), new HttpClientHandler());

        var vm = new EditProjectViewModel(project, client);

        vm.ExpectedPackageIdsText.Should().Be("Pkg.A, Pkg.B");
    }

    [Fact]
    public void Loads_persisted_polling_interval()
    {
        var project = new Project { PollingIntervalMinutes = 30 };
        var client = new FleetApiClient(new HttpClientHandler(), new HttpClientHandler());

        var vm = new EditProjectViewModel(project, client);

        vm.Polling.IsAutomatic.Should().BeTrue();
        vm.Polling.Minutes.Should().Be(30);
    }

    [Fact]
    public void A_freshly_opened_form_has_no_changes()
    {
        var vm = new EditProjectViewModel(AProject(), AClient());

        vm.HasChanges.Should().BeFalse();
    }

    [Fact]
    public void Editing_a_field_leaves_unsaved_changes()
    {
        var vm = new EditProjectViewModel(AProject(), AClient());

        vm.Branch = "develop";

        vm.HasChanges.Should().BeTrue();
    }

    [Fact]
    public void Changing_the_polling_interval_leaves_unsaved_changes()
    {
        var vm = new EditProjectViewModel(AProject(), AClient());

        vm.Polling.IsAutomatic = true;

        vm.HasChanges.Should().BeTrue();
    }

    [Fact]
    public void Restoring_the_original_value_leaves_no_changes()
    {
        var vm = new EditProjectViewModel(AProject(), AClient());

        vm.Name = "Renamed";
        vm.Name = "App";

        vm.HasChanges.Should().BeFalse();
    }

    [Fact]
    public async Task Saving_without_typing_a_token_keeps_the_stored_one()
    {
        var api = new ProjectApi();
        var vm = new EditProjectViewModel(AProjectWithToken(), api.Client) { Branch = "develop" };

        await vm.TrySaveAsync();

        api.SentTokens.Should().Equal((string?)null);
    }

    [Fact]
    public async Task A_typed_token_replaces_the_stored_one()
    {
        var api = new ProjectApi();
        var vm = new EditProjectViewModel(AProjectWithToken(), api.Client) { GitToken = "new-token" };

        await vm.TrySaveAsync();

        api.SentTokens.Should().Equal("new-token");
    }

    [Fact]
    public async Task Clearing_the_stored_token_removes_it_on_save()
    {
        var api = new ProjectApi();
        var vm = new EditProjectViewModel(AProjectWithToken(), api.Client);

        await vm.ClearTokenCommand.Execute();
        var hadChanges = vm.HasChanges;
        await vm.TrySaveAsync();

        hadChanges.Should().BeTrue();
        api.SentTokens.Should().Equal("");
    }

    private static Project AProjectWithToken()
    {
        var project = AProject();
        project.HasGitToken = true;
        return project;
    }

    /// <summary>Coordinator stand-in that records the Git token of every project update.</summary>
    private sealed class ProjectApi : HttpMessageHandler
    {
        public ProjectApi()
        {
            Client = new FleetApiClient(this, this);
            Client.SetBaseAddress("http://localhost:5000");
        }

        public FleetApiClient Client { get; }
        public List<string?> SentTokens { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement;
            SentTokens.Add(body.GetProperty("gitToken").GetString());
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private static Project AProject() =>
        new() { Id = Guid.NewGuid(), Name = "App", GitUrl = "https://example.test/repo.git", Branch = "master" };

    private static FleetApiClient AClient() => new(new HttpClientHandler(), new HttpClientHandler());
}
