using Gareth.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Tests.Host;

public sealed class SilentServerTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Api:BaseUrl", "http://gareth-api.test/");
            builder.UseSetting("Api:AdminKey", "test-admin-key");
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(new ImpatientTimeProvider());
                services.AddHttpClient<IGarethApiClient, GarethApiClient>().ConfigurePrimaryHttpMessageHandler(() => new SilentServerHandler());
            });
        });

    public void Dispose() => _factory.Dispose();

    [Theory(DisplayName = "Dashboard should say that the server took too long to answer on the page of ")]
    [InlineData("the server status", "/", "Could not load the server status.")]
    [InlineData("the accounts", "/accounts", "Could not load the accounts.")]
    [InlineData("one account", "/accounts/1000001", "Could not load the account.")]
    [InlineData("the requests", "/requests", "Could not load the request log.")]
    [InlineData("the game date", "/calendar", "Could not load the game date.")]
    [InlineData("the notices", "/notices", "Could not load notices.")]
    public async Task Test1(string _, string address, string failure)
    {
        Given("a server that takes a request and never answers");
        var client = _factory.CreateClient();

        When("I open the page");
        var html = await client.GetStringAsync(address, Xunit.TestContext.Current.CancellationToken);

        Then("I expect the page to stop loading and say why");
        html.Should().Contain($"{failure} The server took too long to answer. Reload the page to try again.");
    }

    [Fact(DisplayName = "Dashboard should stop asking the server when the person gives up first")]
    public async Task Test2()
    {
        Given("a server that never answers, and a person who leaves at once");
        using var gaveUp = new CancellationTokenSource();
        await gaveUp.CancelAsync();
        using var handler = new AnswerTimeLimitHandler(TimeProvider.System) { InnerHandler = new SilentServerHandler() };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://gareth-api.test/") };

        When("the dashboard asks for the status");
        var ask = () => new GarethApiClient(client).GetStatusAsync(gaveUp.Token);

        Then("I expect the request cancelled, not reported as slow");
        await ask.Should().ThrowAsync<OperationCanceledException>();
    }
}
