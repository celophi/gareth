using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserDeleteSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long FreshNumber = 7;
    private const long FriendNumber = 5;

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    public UserDeleteSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "User delete should move the device to a fresh account number, keep the old player and drop their friendships")]
    public async Task Test1()
    {
        When("I delete my user data");
        var response = await _httpClient.PostGameAsync(
            "/api/user/delete", new TestDummyParameterRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the delete accepted");
        response.ShouldBeOk();
        (await response.ReadGameContentAsAsync<TestUserDeleteResponseViewModel>()).Code.Should().Be(0);

        Then("I expect the device moved to the fresh number, so its next sign-in starts a new player");
        var moved = TestDevice.Account with { Number = FreshNumber };
        _gameDatabaseProviderMock.Verify(a => a.MoveAccountAsync(Defaults.AccountNumber, ItShould.Be(moved)), Times.Once());

        Then("I expect any transfer code of the old player cancelled, as the game warns");
        _gameDatabaseProviderMock.Verify(a => a.DeleteDataTransferAsync(Defaults.AccountNumber), Times.Once());

        Then("I expect the old player's friendships and friend requests removed, so no one keeps a friend who left");
        _gameDatabaseProviderMock.Verify(a => a.DeleteFriendshipsOfAsync(Defaults.AccountNumber), Times.Once());

        Then("I expect the old player left alone");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }
}
