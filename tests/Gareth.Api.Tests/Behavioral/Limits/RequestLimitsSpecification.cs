using System.Net;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Behavioral.Limits;

public sealed class RequestLimitsSpecification : IDisposable
{
    private const string Player = "203.0.113.9";
    private const string OtherPlayer = "203.0.113.10";

    private BehavioralTestContext<Program>? _context;

    public void Dispose() => _context?.Dispose();

    [Fact(DisplayName = "Request limits should let game requests reach the server when their address is within the limit")]
    public async Task Test1()
    {
        Given("a limit of 2 game requests a minute, and one game request already sent from one address");
        Start(requestsPerMinute: 2);
        var first = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        When("the address sends a second");
        var second = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        Then("I expect both to reach the server");
        first.Response.StatusCode.Should().NotBe((int)HttpStatusCode.ServiceUnavailable);
        second.Response.StatusCode.Should().NotBe((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should refuse a game request with 503 when its address is over the limit")]
    public async Task Test2()
    {
        Given("a limit of 2 game requests a minute, and 2 game requests already sent from one address");
        Start(requestsPerMinute: 2);
        for (var request = 0; request < 2; request++)
        {
            await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);
        }

        When("the address sends a third");
        var third = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        Then("I expect it refused");
        third.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should keep refusing a game request with 503 and say when to retry when its address stays over the limit")]
    public async Task Test3()
    {
        Given("a limit of 2 game requests a minute, and 3 game requests already sent from one address");
        Start(requestsPerMinute: 2);
        for (var request = 0; request < 3; request++)
        {
            await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);
        }

        When("the address sends one more");
        var refused = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        Then("I expect it refused with a time to retry");
        refused.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
        int.Parse(refused.Response.Headers.RetryAfter.ToString(), System.Globalization.CultureInfo.InvariantCulture).Should().BeInRange(1, 60);
    }

    [Fact(DisplayName = "Request limits should count each address on its own")]
    public async Task Test4()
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
    public async Task Test5(string _, string path)
    {
        Given("a limit of 1 game request a minute, and one address that asked for it 4 times");
        Start(requestsPerMinute: 1);
        var statuses = new List<int>();
        for (var request = 0; request < 4; request++)
        {
            statuses.Add((await SendAsync(HttpMethods.Get, path, Player)).Response.StatusCode);
        }

        When("the address asks for it a fifth time");
        var fifth = await SendAsync(HttpMethods.Get, path, Player);

        Then("I expect none refused for the limit");
        statuses.Append(fifth.Response.StatusCode).Should().NotContain((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should refuse a new account when its address made too many this hour")]
    public async Task Test6()
    {
        Given("a limit of 1 new account an hour, and one new account asked for from one address");
        Start(newAccountsPerHour: 1);
        await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player);

        When("the address asks for a second new account");
        var second = await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player);

        Then("I expect the second refused");
        second.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should refuse no game request when the limits are 0")]
    public async Task Test7()
    {
        Given("both limits at 0, and one address that sent 19 game requests");
        Start();
        var statuses = new List<int>();
        for (var request = 0; request < 19; request++)
        {
            statuses.Add((await SendAsync(HttpMethods.Post, "/api/user/client/id", Player)).Response.StatusCode);
        }

        When("the address sends a twentieth");
        var last = await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        Then("I expect none refused for a limit");
        statuses.Append(last.Response.StatusCode).Should().NotContain((int)HttpStatusCode.ServiceUnavailable);
    }

    [Fact(DisplayName = "Request limits should refuse no new account when the limits are 0")]
    public async Task Test8()
    {
        Given("both limits at 0, and one address that asked for 19 new accounts");
        Start();
        var statuses = new List<int>();
        for (var request = 0; request < 19; request++)
        {
            statuses.Add((await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player)).Response.StatusCode);
        }

        When("the address asks for a twentieth");
        var last = await SendAsync(HttpMethods.Post, "/v1.0/auth/initialize", Player);

        Then("I expect none refused for a limit");
        statuses.Append(last.Response.StatusCode).Should().NotContain((int)HttpStatusCode.ServiceUnavailable);
    }

    [Theory(DisplayName = "Request limits should count the game's web pages with its other requests, and refuse ")]
    [InlineData("the notices page", "/web/notice")]
    [InlineData("a notice's image", TestNotices.ImageUrl)]
    [InlineData("a page asked for by a client patched with a region", "/us////////////web/announcement")]
    public async Task Test9(string _, string path)
    {
        Given("a limit of 1 request a minute, used up by a game request");
        Start(requestsPerMinute: 1);
        _context!.Mock<IGameDatabaseProvider>().SetUpActiveNotices();
        await SendAsync(HttpMethods.Post, "/api/user/client/id", Player);

        When("the same address opens the page");
        var page = await SendAsync(HttpMethods.Get, path, Player);

        Then("I expect it refused");
        page.Response.StatusCode.Should().Be((int)HttpStatusCode.ServiceUnavailable);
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
