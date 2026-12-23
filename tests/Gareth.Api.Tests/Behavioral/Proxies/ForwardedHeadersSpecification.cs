using System.Net;
using Gareth.Infrastructure.Providers.RequestLog;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Behavioral.Proxies;

public sealed class ForwardedHeadersSpecification : IDisposable
{
    private const string Player = "203.0.113.9";
    private const string Proxy = "172.18.0.5";

    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource<RequestLogDataModel> _recorded = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private BehavioralTestContext<Program>? _context;

    public void Dispose() => _context?.Dispose();

    [Fact(DisplayName = "Forwarded headers should give the player's address when the request comes from a trusted proxy")]
    public async Task Test1()
    {
        Given("a server that trusts the proxy's network");
        Start("172.16.0.0/12");

        When("the proxy passes on a request from the player");
        var context = await SendMaintenanceRequestAsync(Proxy, Player);

        Then("I expect the player's address, recorded and seen by the server, and the https scheme");
        (await ClientAddressRecordedAsync()).Should().Be(Player);
        context.Request.Scheme.Should().Be("https");
    }

    [Fact(DisplayName = "Forwarded headers should be ignored when the request comes from outside the trusted networks")]
    public async Task Test2()
    {
        Given("a server that trusts the proxy's network");
        Start("172.16.0.0/12");

        When("someone on the internet sends a request claiming to forward another address");
        await SendMaintenanceRequestAsync("198.51.100.4", Player);

        Then("I expect the sender's own address");
        (await ClientAddressRecordedAsync()).Should().Be("198.51.100.4");
    }

    [Fact(DisplayName = "Forwarded headers should be ignored when no proxy is trusted")]
    public async Task Test3()
    {
        Given("a server that trusts no proxy");
        Start(string.Empty);

        When("a request claims to forward another address");
        await SendMaintenanceRequestAsync(Proxy, Player);

        Then("I expect the sender's own address");
        (await ClientAddressRecordedAsync()).Should().Be(Proxy);
    }

    [Fact(DisplayName = "Forwarded headers should give the plain IPv4 address when the proxy's address arrives as IPv6-mapped")]
    public async Task Test4()
    {
        Given("a server that trusts the proxy's network");
        Start("172.16.0.0/12");

        When("the proxy's address arrives in its IPv6-mapped form");
        await SendMaintenanceRequestAsync(IPAddress.Parse(Proxy).MapToIPv6().ToString(), Player);

        Then("I expect the player's address");
        (await ClientAddressRecordedAsync()).Should().Be(Player);
    }

    #region Helpers

    private void Start(string trustedNetworks)
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Proxy:TrustedNetworks"] = trustedNetworks;
        _context = new BehavioralTestContext<Program>(arguments);
        var requestLogMock = _context.Mock<IRequestLogProvider>();
        requestLogMock
            .Setup(a => a.AppendAsync(It.IsAny<RequestLogDataModel>()))
            .Callback((RequestLogDataModel entry) => _recorded.TrySetResult(entry))
            .Returns(Task.CompletedTask);
    }

    private Task<HttpContext> SendMaintenanceRequestAsync(string from, string forwardedFor) =>
        _context!.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = "/maintenance";
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            context.Request.Headers["X-Forwarded-Proto"] = "https";
            context.Connection.RemoteIpAddress = IPAddress.Parse(from);
        });

    private async Task<string?> ClientAddressRecordedAsync() =>
        (await _recorded.Task.WaitAsync(Deadline, TestContext.Current.CancellationToken)).ClientAddress;

    #endregion
}
