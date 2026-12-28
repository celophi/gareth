using System.Net;
using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;
using Microsoft.AspNetCore.Http;

namespace Gareth.Api.Tests.Behavioral.Admin;

public class AdminStatusSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const int AdminPort = 8901;
    private const int GamePort = 8900;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;

    private string? _adminKey = Defaults.AdminKey;

    public AdminStatusSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.CountAccountsAsync())
            .ReturnsAsync(() => 3);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.PublicKeyFingerprint)
            .Returns(() => "9f86d081884c7d65");

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin status should return the account count, signing key and protocol settings")]
    public async Task Test1()
    {
        When("I get the server status");
        var response = await GetStatusAsync();

        Then("I expect the response to be ok");
        response.ShouldBeOk();

        Then("I expect the following status");
        var status = await response.ReadContentAsAsync<TestServerStatus>();
        status.Should().BeEquivalentTo(
            new TestServerStatus
            {
                Version = string.Empty,
                AccountCount = 3,
                SigningKeyFingerprint = "9f86d081884c7d65",
                ServerHash = "gareth",
                CatalogHash = null,
                MaintenanceEnabled = false,
            },
            options => options.Excluding(s => s.Version));
    }

    [Theory(DisplayName = "Admin status should return unauthorized when the admin key ")]
    [InlineData("is missing", null)]
    [InlineData("is wrong", "not-the-admin-key")]
    public async Task Test2(string _, string? adminKey)
    {
        Given("the admin key is not the configured one");
        _adminKey = adminKey;

        When("I get the server status");
        var response = await GetStatusAsync();

        Then("I expect the response to be unauthorized");
        response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "Admin status should not read the database when the admin key is wrong")]
    public async Task Test3()
    {
        Given("the admin key is wrong");
        _adminKey = "not-the-admin-key";

        When("I get the server status");
        await GetStatusAsync();

        Then("I expect the accounts not to have been counted");
        _gameDatabaseProviderMock.Verify(a => a.CountAccountsAsync(), Times.Never());
    }

    [Fact(DisplayName = "Admin status should answer requests that arrive on the admin port")]
    public async Task Test4()
    {
        Given("a server with an admin port");
        var adminPort = ServerWithAdminPort();
        using var server = adminPort.Server;

        When("I get the server status on the admin port");
        var response = await GetStatusAsync(server, AdminPort);

        Then("I expect the status");
        response.Response.StatusCode.Should().Be((int)HttpStatusCode.OK);
    }

    [Fact(DisplayName = "Admin status should hide requests that arrive on the game port")]
    public async Task Test5()
    {
        Given("a server with an admin port");
        var adminPort = ServerWithAdminPort();
        using var server = adminPort.Server;

        When("I get the server status on the game port, with the right admin key");
        var response = await GetStatusAsync(server, GamePort);

        Then("I expect not found, and the accounts not counted");
        response.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
        adminPort.DatabaseMock.Verify(a => a.CountAccountsAsync(), Times.Never());
    }

    [Fact(DisplayName = "Admin status should hide requests on the game port that name the admin port in their Host header")]
    public async Task Test6()
    {
        Given("a server with an admin port");
        var adminPort = ServerWithAdminPort();
        using var server = adminPort.Server;

        When("I get the server status on the game port, claiming the admin port as the host");
        var response = await GetStatusAsync(server, GamePort, $"localhost:{AdminPort}");

        Then("I expect not found");
        response.Response.StatusCode.Should().Be((int)HttpStatusCode.NotFound);
    }

    #region Helpers

    private Task<HttpResponseMessage> GetStatusAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin/status");

        if (_adminKey is not null)
        {
            request.Headers.Add("X-Admin-Key", _adminKey);
        }

        return _httpClient.SendAsync(request);
    }

    private static (BehavioralTestContext<Program> Server, Mock<IGameDatabaseProvider> DatabaseMock) ServerWithAdminPort()
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Admin:Port"] = AdminPort;
        var server = new BehavioralTestContext<Program>(arguments);
        var databaseMock = server.Mock<IGameDatabaseProvider>();
        databaseMock.Setup(a => a.CountAccountsAsync()).ReturnsAsync(3);
        server.Mock<IResponseSigningProvider>().Setup(a => a.PublicKeyFingerprint).Returns("9f86d081884c7d65");
        return (server, databaseMock);
    }

    private static Task<HttpContext> GetStatusAsync(BehavioralTestContext<Program> server, int localPort, string host = "localhost") =>
        server.Server.SendAsync(context =>
        {
            context.Request.Method = HttpMethods.Get;
            context.Request.Path = "/admin/status";
            context.Request.Host = new HostString(host);
            context.Request.Headers["X-Admin-Key"] = Defaults.AdminKey;
            context.Connection.LocalPort = localPort;
        });

    #endregion
}
