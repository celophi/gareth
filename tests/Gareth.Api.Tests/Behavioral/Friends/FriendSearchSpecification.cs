using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendSearchSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    public FriendSearchSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _players[_players.FindIndex(player => player.Number == saved.Number)] = saved)
            .ReturnsAsync(DocumentSave.Saved);

        var masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Friend search should find another player by user id")]
    public async Task Test1()
    {
        When("I search for Hawk's player ID");
        var response = await SearchAsync(UserIdOf(Hawk));

        Then("I expect Hawk's profile");
        await response.ShouldBeOkWithGameResponseAsync(new TestFriendSearchResponseViewModel
        {
            Code = 0,
            UserProfile = Profile(Hawk, "Hawk", 2, seenDaysAgo: 5),
        });
    }

    [Theory(DisplayName = "Friend search should refuse with the game's player not found code when the id is ")]
    [InlineData(1000001)]
    [InlineData(1000099)]
    [InlineData(42)]
    public async Task Test2(long targetUserId)
    {
        When("I search for my own id, an unused one, or one that is not a player id");
        var response = await SearchAsync(targetUserId);

        Then("I expect the search refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendPlayerNotFound",
            "No other player has this user id, or they are not a friend.",
            $"No other player has user id {targetUserId}.");
    }

    [Fact(DisplayName = "Friend search should show the title on the player's selected party")]
    public async Task Test3()
    {
        Given("Hawk shows a title on their second party, which is selected");
        var hawk = _players.FindIndex(player => player.Number == Hawk);
        _players[hawk] = _players[hawk] with
        {
            Parties = [new PartyDataModel { PartyId = 1 }, new PartyDataModel { PartyId = 2, MasterUserTitleId = TitleId }],
            SelectedPartyId = 2,
        };

        When("I search for Hawk");
        var response = await SearchAsync(UserIdOf(Hawk));

        Then("I expect the title on Hawk's profile");
        (await response.ReadGameContentAsAsync<TestFriendSearchResponseViewModel>()).UserProfile.MasterUserTitleId.Should().Be(TitleId);
    }

    #region Helpers

    private static TestUserProfileViewModel Profile(long number, string name, int rank, int seenDaysAgo) => new()
    {
        UserId = UserIdOf(number),
        Name = name,
        Rank = new TestUserRankViewModel { Exp = rank * 100, Level = rank },
        FavoriteMasterCharacterId = 600100000000 + number,
        MasterUserTitleId = 0,
        LoginAt = Defaults.UtcNow.AddDays(-seenDaysAgo).ToUnixTimeSeconds(),
        RegisteredAt = DateTimeOffset.FromUnixTimeSeconds(Defaults.RegisteredAtUnixSeconds).ToUnixTimeSeconds(),
        LastUpdatedAt = Defaults.UtcNow.AddDays(-seenDaysAgo).ToUnixTimeSeconds(),
    };

    private Task<HttpResponseMessage> SearchAsync(long targetUserId) => _httpClient.PostGameAsync(
        "/api/friend/search", new TestFriendTargetRequestViewModel { TargetUserId = targetUserId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
