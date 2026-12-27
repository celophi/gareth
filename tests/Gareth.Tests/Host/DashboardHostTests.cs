using System.Net;
using System.Text.Json;
using Gareth.Services;
using Gareth.Shared;
using Gareth.Tests.Screens;
using Gareth.Tests.Pages;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Host;

public sealed class DashboardHostTests : IDisposable
{
    private static readonly ServerStatus Status = new("1.0.0", 3, "9f86d081884c7d65", "gareth", null, false);

    private readonly WebApplicationFactory<Program> _factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Api:BaseUrl", "http://gareth-api.test/");
            builder.UseSetting("Api:AdminKey", "test-admin-key");
            builder.ConfigureTestServices(services => services.AddSingleton<IGarethApiClient>(
                new StubGarethApiClient
                {
                    Status = () => Task.FromResult(Status),
                    ExportPlayer = userId => userId == 1000002
                        ? Task.FromResult(new PlayerTransferPackage(1, userId, "Trevor", JsonDocument.Parse("""{"name":"Trevor","gems":40}""").RootElement.Clone())
                        {
                            Sha256 = "6b8661af1a9bb0d67dd51b3ad3cb2ab3e88b59a232af0593c648d4dc85b2fcae",
                        })
                        : throw new HttpRequestException("Missing", null, HttpStatusCode.NotFound),
                }));
        });

    public void Dispose() => _factory.Dispose();

    [Fact(DisplayName = "Dashboard should serve the status page inside the main layout with its own title")]
    public async Task Test1()
    {
        Given("a dashboard client");
        var client = _factory.CreateClient();

        When("I open the dashboard's home address");
        var response = await client.GetAsync("/", Xunit.TestContext.Current.CancellationToken);

        Then("I expect the status page, titled, with the skip link and primary navigation");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync(Xunit.TestContext.Current.CancellationToken);
        var screen = Screen.Of(html);
        screen.Title.Should().Be("Status · Gareth");
        screen.Links[0].Name.Should().Be("Skip to main content");
        screen.Section("Primary").Links.Should().NotBeEmpty();
        screen.Headings.Should().Contain("Server status");
    }

    [Fact(DisplayName = "Dashboard should answer an unknown address with not found and the not found page in the main layout")]
    public async Task Test2()
    {
        Given("a dashboard client");
        var client = _factory.CreateClient();

        When("I open an address with no page");
        var response = await client.GetAsync("/no-such-page", Xunit.TestContext.Current.CancellationToken);

        Then("I expect a 404 that still shows the not found page and the navigation");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var html = await response.Content.ReadAsStringAsync(Xunit.TestContext.Current.CancellationToken);
        var screen = Screen.Of(html);
        screen.Title.Should().Be("Not found · Gareth");
        screen.Headings.Should().Contain("Page not found");
        screen.Section("Primary").Links.Should().NotBeEmpty();
    }

    [Fact(DisplayName = "Dashboard should download only the selected player's export without caching it")]
    public async Task Test3()
    {
        Given("Trevor's single-player export is available");
        var client = _factory.CreateClient();

        When("I download his export from the account screen");
        var response = await client.GetAsync("/accounts/1000002/export", Xunit.TestContext.Current.CancellationToken);

        Then("I expect a private JSON attachment containing Trevor's progress");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        response.Content.Headers.ContentDisposition!.FileName.Should().Be("gareth-player-1000002.json");
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var json = await response.Content.ReadAsStringAsync(Xunit.TestContext.Current.CancellationToken);
        json.Should().Contain("\"sourceUserId\":1000002").And.Contain("\"name\":\"Trevor\"");
        json.Should().NotContain("devicePublicKey");
    }

    [Fact(DisplayName = "Dashboard should not offer a download for an account with no player export")]
    public async Task Test4()
    {
        Given("an account with no player export");
        var client = _factory.CreateClient();

        When("I request its export");
        var response = await client.GetAsync("/accounts/1000099/export", Xunit.TestContext.Current.CancellationToken);

        Then("I expect not found without a JSON attachment");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentDisposition.Should().BeNull();
    }
}
