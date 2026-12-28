using Gareth.Api.Tests.TestModels.Users;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserCodeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long FreshNumber = 7;
    private const long FriendNumber = 5;

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    public UserCodeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock
            .Setup(a => a.NextAccountNumberAsync())
            .ReturnsAsync(FreshNumber);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => number == FriendNumber
                ? new PlayerDataModel
                {
                    Number = FriendNumber,
                    RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                    Name = "Riesz",
                    Comment = "Hello",
                    WeaponLevels = [new WeaponLevelDataModel { WeaponType = 3, Exp = 12, Level = 4 }],
                }
                : null);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User code should refuse every serial code, since Gareth has none")]
    public async Task Test1()
    {
        When("I enter a serial code");
        var response = await _httpClient.PostGameAsync(
            "/api/user/code", new TestUserCodeRequestViewModel { Id = "BETA-1234", Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the code refused as one that does not exist");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SerialCodeNotFound", "This serial code does not exist. Gareth has no serial codes.", "Serial code 'BETA-1234' does not exist.");
    }
}
