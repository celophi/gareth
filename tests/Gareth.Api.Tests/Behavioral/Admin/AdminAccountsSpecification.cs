using Gareth.Api.Tests.TestModels.Admin;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Admin;

public class AdminAccountsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<AccountDataModel> _accounts =
    [
        new()
        {
            Number = 1,
            Uuid = Defaults.Uuid,
            DeviceId = Defaults.DeviceId,
            DevicePublicKey = Defaults.DevicePublicKey,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        },
        new()
        {
            Number = 2,
            Uuid = "b2c3d4e5f60718293a4b5c6d7e8f90a1",
            DeviceId = "second-device",
            DevicePublicKey = Defaults.DevicePublicKey,
            RegisteredAt = Defaults.UtcNowUnixSeconds,
        },
    ];

    private readonly List<PlayerDataModel> _players =
    [
        new()
        {
            Number = 1,
            Name = "Quilta",
            Gender = 2,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        },
    ];

    public AdminAccountsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.ListAccountsAsync())
            .ReturnsAsync(() => _accounts);
        _gameDatabaseProviderMock
            .Setup(a => a.ListPlayerNamesAsync())
            .ReturnsAsync(() => _players);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Admin accounts should return each device account with its player when it has enrolled")]
    public async Task Test1()
    {
        When("I list the accounts");
        var response = await ListAccountsAsync();

        Then("I expect the response to be ok with the following accounts");
        await response.ShouldBeOkWithResponseAsync(new List<TestAccountSummary>
        {
            new()
            {
                UserId = 1000001,
                XUid = "1000000000000001",
                Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90",
                Name = "Quilta",
                RegisteredAt = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero),
            },
            new()
            {
                UserId = null,
                XUid = "1000000000000002",
                Uuid = "b2c3d4e5f60718293a4b5c6d7e8f90a1",
                Name = null,
                RegisteredAt = new DateTimeOffset(2026, 12, 13, 9, 30, 0, TimeSpan.Zero),
            },
        });
    }

    #region Helpers

    private Task<HttpResponseMessage> ListAccountsAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin/accounts");
        request.Headers.Add("X-Admin-Key", Defaults.AdminKey);

        return _httpClient.SendAsync(request);
    }

    #endregion
}
