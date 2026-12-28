using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendRecommendSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    private readonly TestDummyParameterRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public FriendRecommendSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Friend recommend should ask for up to ten of the highest ranked players and show the most recently seen first, leaving out the player, friends and applications")]
    public async Task Test1()
    {
        When("I look at the recommended players");
        var response = await _httpClient.PostGameAsync("/api/friend/recommend", _request, Defaults.PlayerId);

        Then("I expect the players found, the most recently seen first");
        await response.ShouldBeOkWithGameResponseAsync(new TestFriendProfilesResponseViewModel
        {
            Code = 0,
            UserProfiles = [Profile(Lise, "Lise", 10, seenDaysAgo: 4), Profile(Hawk, "Hawk", 2, seenDaysAgo: 5)],
        });

        Then("I expect them asked without a rank, and without me, Riesz, Duran or Angela");
        _gameDatabaseProviderMock.Verify(
            a => a.ListSuggestedPlayerCardsAsync(It.Is<IReadOnlyCollection<long>>(excluded => IsEveryoneKnown(excluded)), null, 10),
            Times.Once());
    }

    #region Helpers

    private static bool IsEveryoneKnown(IReadOnlyCollection<long> excluded) =>
        excluded.Order().SequenceEqual([Defaults.AccountNumber, Riesz, Duran, Angela]);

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

    #endregion
}
