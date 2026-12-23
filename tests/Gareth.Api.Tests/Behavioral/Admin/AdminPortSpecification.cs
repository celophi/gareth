using System.Net;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Behavioral.Admin;

public sealed class AdminPortSpecification : IDisposable
{
    private const int AdminPort = 8901;
    private const int GamePort = 8900;

    private readonly BehavioralTestContext<Program> _context = new(WithAdminPort());
    private readonly Mock<IGameDatabaseProvider> _databaseMock;

    public AdminPortSpecification()
    {
        _databaseMock = _context.Mock<IGameDatabaseProvider>();
        _databaseMock.Setup(a => a.CountAccountsAsync()).ReturnsAsync(3);
        _context.Mock<IResponseSigningProvider>().Setup(a => a.PublicKeyFingerprint).Returns("9f86d081884c7d65");
    }

    public void Dispose() => _context.Dispose();

    [Fact(DisplayName = "Admin port should answer admin requests that arrive on the admin port")]
    public async Task Test1()
    {
        When("I get the server status on the admin port");
        var response = await GetStatusAsync(AdminPort);

        Then("I expect the status");
        response.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Admin port should hide admin requests that arrive on the game port")]
    public async Task Test2()
    {
        When("I get the server status on the game port, with the right admin key");
        var response = await GetStatusAsync(GamePort);

        Then("I expect not found, and the accounts not counted");
        response.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        _databaseMock.Verify(a => a.CountAccountsAsync(), Times.Never());
    }

    [Fact(DisplayName = "Admin port should hide admin requests on the game port that name the admin port in their Host header")]
    public async Task Test3()
    {
        When("I get the server status on the game port, claiming the admin port as the host");
        var response = await GetStatusAsync(GamePort, $"localhost:{AdminPort}");

        Then("I expect not found");
        response.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
    }

    #region Helpers

    private static Dictionary<string, object> WithAdminPort()
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Admin:Port"] = AdminPort;
        return arguments;
    }

    private Task<HttpContext> GetStatusAsync(int localPort, string host = "localhost") =>
        _context.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = "/admin/status";
            context.Request.Host = new HostString(host);
            context.Request.Headers["X-Admin-Key"] = Defaults.AdminKey;
            context.Connection.LocalPort = localPort;
        });

    #endregion
}
