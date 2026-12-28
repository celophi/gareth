using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    private readonly TestDummyParameterRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public FriendGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Friend gets should list the player's friends and count them toward the friend missions")]
    public async Task Test1()
    {
        When("I open the friend list");
        var response = await _httpClient.PostGameAsync("/api/friend/gets", _request, Defaults.PlayerId);

        Then("I expect only Riesz, my one friend, with their profile");
        await response.ShouldBeOkWithGameResponseAsync(new TestFriendProfilesResponseViewModel
        {
            Code = 0,
            UserProfiles = [Profile(Riesz, "Riesz", 5, seenDaysAgo: 1)],
        });

        Then("I expect the friend mission saved at one friend");
        Me().Missions.Should().ContainEquivalentOf(Record(CountedMissionId, 1, MissionStatus.Progress));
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

    private PlayerDataModel Me() => _players.Single(player => player.Number == Defaults.AccountNumber);

    #endregion
}
