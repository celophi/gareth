using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserProfileSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long FreshNumber = 7;
    private const long FriendNumber = 5;

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    public UserProfileSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "User profile should send another player's status and weapon levels")]
    public async Task Test1()
    {
        When("I open the profile of player 1000005");
        var response = await _httpClient.PostGameAsync(
            "/api/user/profile", new TestUserProfileRequestViewModel { TargetUserId = 1000005, Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect their name, comment and stored weapon level");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestUserProfileResponseViewModel>();
        var status = body.UserStatus;
        status.Name.Should().Be("Riesz");
        status.Comment.Should().Be("Hello");
        body.WeaponLevels.Should().Contain(new TestWeaponLevelViewModel { WeaponType = 3, Exp = 12, Level = 4 });
        await response.ShouldContainNoNullsAsync();
    }

    [Theory(DisplayName = "User profile should refuse a user id no player has, such as ")]
    [InlineData("one in the range of user ids", 1000009)]
    [InlineData("one below every user id", 42)]
    public async Task Test2(string _, long targetUserId)
    {
        When("I open the profile of a user id no player has");
        var response = await _httpClient.PostGameAsync(
            "/api/user/profile", new TestUserProfileRequestViewModel { TargetUserId = targetUserId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the profile refused with the game's user not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ProfileNotFound", "No player has this user id.", $"No player has user id {targetUserId}.");
    }
}
