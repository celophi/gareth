using System.Net;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Admin;

public class GetStatusSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;

    private string? _adminKey = Defaults.AdminKey;

    public GetStatusSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Get status should return the account count, signing key and protocol settings")]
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
                AccountCount = 3,
                SigningKeyFingerprint = "9f86d081884c7d65",
                ServerHash = "gareth",
                CatalogHash = null,
                MaintenanceEnabled = false,
            },
            options => options.Excluding(s => s.Version));
    }

    [Theory(DisplayName = "Get status should return unauthorized when the admin key ")]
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

    [Fact(DisplayName = "Get status should not read the database when the admin key is wrong")]
    public async Task Test3()
    {
        Given("the admin key is wrong");
        _adminKey = "not-the-admin-key";

        When("I get the server status");
        await GetStatusAsync();

        Then("I expect the accounts not to have been counted");
        _gameDatabaseProviderMock.Verify(a => a.CountAccountsAsync(), Times.Never());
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

    #endregion
}
