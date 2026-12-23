using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserAccountSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long FreshNumber = 7;
    private const long FriendNumber = 5;

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    public UserAccountSpecification(WebApplicationFactoryFixture webApplicationFactory)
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
        (await response.ReadGameJsonAsync()).GetProperty("code").GetInt32().Should().Be(0);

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

    [Fact(DisplayName = "User code should refuse every serial code, since Gareth has none")]
    public async Task Test2()
    {
        When("I enter a serial code");
        var response = await _httpClient.PostGameAsync(
            "/api/user/code", new TestUserCodeRequestViewModel { Id = "BETA-1234", Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the code refused as one that does not exist");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "SerialCodeNotFound", "This serial code does not exist. Gareth has no serial codes.", "Serial code 'BETA-1234' does not exist.");
    }

    [Fact(DisplayName = "User profile should send another player's status and weapon levels")]
    public async Task Test3()
    {
        When("I open the profile of player 1000005");
        var response = await _httpClient.PostGameAsync(
            "/api/user/profile", new TestUserProfileRequestViewModel { TargetUserId = 1000005, Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect their name, comment and stored weapon level");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var status = body.GetProperty("userStatus");
        status.GetProperty("name").GetString().Should().Be("Riesz");
        status.GetProperty("comment").GetString().Should().Be("Hello");
        body.GetProperty("weaponLevels").EnumerateArray().Select(level => level.GetRawText())
            .Should().Contain("""{"weaponType":3,"exp":12,"level":4}""");
        body.ShouldContainNoNulls();
    }

    [Theory(DisplayName = "User profile should refuse a user id no player has, such as ")]
    [InlineData("one in the range of user ids", 1000009)]
    [InlineData("one below every user id", 42)]
    public async Task Test4(string _, long targetUserId)
    {
        When("I open the profile of a user id no player has");
        var response = await _httpClient.PostGameAsync(
            "/api/user/profile", new TestUserProfileRequestViewModel { TargetUserId = targetUserId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the profile refused with the game's user not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ProfileNotFound", "No player has this user id.", $"No player has user id {targetUserId}.");
    }
}
