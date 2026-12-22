using System.Net;
using Gareth.Infrastructure.Providers.Signing;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Behavioral.Limits;

public sealed class RequestLimitsSpecification : IDisposable
{
    private const string Player = "203.0.113.9";
    private const string OtherPlayer = "203.0.113.10";

    private BehavioralTestContext<Program>? _context;

    public void Dispose() => _context?.Dispose();

    [Fact(DisplayName = "Request limits should refuse a game request with 503 and say when to retry when its address is over the limit")]
    public async Task Test1()
    {
        Given("a limit of 2 game requests a minute");
        Start(requestsPerMinute: 2);

        When("one address sends 3 game requests");
        var statuses = new List<int>();
        for (var request = 0; request < 3; request++)
        {
            statuses.Add((await SendAsync(HttpMethods.Post, "/api/user/client/id", Player)).Response.StatusCode);
        }

        var refused = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        Then("I expect the first 2 to reach the server, and the rest refused with a time to retry");
        statuses.Take(2).Should().NotContain((int)HttpStatusCode.ServiceUnavailable);
        statuses[2].Should().Be((int)HttpStatusCode.ServiceUnavailable);
        refused.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
        int.Parse(refused.Response.Headers.RetryAfter.ToString(), System.Globalization.CultureInfo.InvariantCulture).Should().BeInRange(1, 60);
    }

    [Fact(DisplayName = "Request limits should count each address on its own")]
    public async Task Test2()
    {
        Given("a limit of 1 game request a minute, used up by one address");
        Start(requestsPerMinute: 1);
        await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        When("another address sends a game request");
        var context = await SendAsync(HttpMethods.Post, "/api/user/client/id", OtherPlayer);

        Then("I expect it to reach the server");
        context.Response.StatusCode.Should().NotBe((int)HttpStatusCode.ServiceUnavailable);
    }

    [Theory(DisplayName = "Request limits should not limit requests that are not game requests, such as ")]
    [InlineData("the maintenance notice", "/maintenance")]
    [InlineData("an asset", "/assets/Android/catalog_1.hash")]
    public async Task Test3(string _, string path)
    {
        Given("a limit of 1 game request a minute");
        Start(requestsPerMinute: 1);

        When("one address asks for it 5 times");
        var statuses = new List<int>();
        for (var request = 0; request < 5; request++)
        {
            statuses.Add((await SendAsync(HttpMethods.Get, path, Player)).Response.StatusCode);
        }

        Then("I expect none refused for the limit");
        statuses.Should().NotContain((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should refuse a new account when its address made too many this hour")]
    public async Task Test4()
    {
        Given("a limit of 1 new account an hour");
        Start(newAccountsPerHour: 1);

        When("one address asks for 2 new accounts");
        await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player);
        var second = await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player);

        Then("I expect the second refused");
        second.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should refuse nothing when the limits are 0")]
    public async Task Test5()
    {
        Given("both limits at 0");
        Start();

        When("one address sends 20 game requests and asks for 20 new accounts");
        var statuses = new List<int>();
        for (var request = 0; request < 20; request++)
        {
            statuses.Add((await SendAsync(HttpMethods.Post, "/api/user/client/id", Player)).Response.StatusCode);
            statuses.Add((await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player)).Response.StatusCode);
        }

        Then("I expect none refused for a limit");
        statuses.Should().NotContain((int)HttpStatusCode.ServiceUnavailable);
    }

    #region Helpers

    private void Start(int requestsPerMinute = 0, int newAccountsPerHour = 0)
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Limits:RequestsPerMinute"] = requestsPerMinute;
        arguments["Limits:NewAccountsPerHour"] = newAccountsPerHour;
        _context = new BehavioralTestContext<Program>(arguments);
        _context.Mock<IResponseSigningProvider>().Setup(a => a.Sign(It.IsAny<byte[]>())).Returns(Defaults.Signature);
    }

    private Task<HttpContext> SendAsync(string method, string path, string from) =>
        _context!.Server.SendAsync(context =>
        {
            context.Request.Method = method;
            context.Request.Path = path;
            context.Connection.RemoteIpAddress = IPAddress.Parse(from);
        });

    #endregion
}
