using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendDeleteSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    public FriendDeleteSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock
            .Setup(a => a.ApproveFriendshipAsync(It.IsAny<string>(), It.IsAny<long>()))
            .Callback((string id, long approvedAt) =>
            {
                var index = _friendships.FindIndex(friendship => friendship.Id == id);
                _friendships[index] = _friendships[index] with { ApprovedAt = approvedAt };
            })
            .ReturnsAsync(true);
        _gameDatabaseProviderMock
            .Setup(a => a.DeleteFriendshipAsync(It.IsAny<string>()))
            .Callback((string id) => _friendships.RemoveAll(friendship => friendship.Id == id))
            .ReturnsAsync(true);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _players[_players.FindIndex(player => player.Number == saved.Number)] = saved)
            .ReturnsAsync(DocumentSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(It.IsAny<int>())).Returns(10);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Friend delete should end a friendship and move the friend missions down")]
    public async Task Test1()
    {
        Given("my friend mission stood at one friend");
        var me = _players.FindIndex(player => player.Number == Defaults.AccountNumber);
        _players[me] = _players[me] with { Missions = [Record(CountedMissionId, 1, MissionStatus.Progress)] };

        When("I remove Riesz");
        var response = await RemoveAsync(UserIdOf(Riesz));

        Then("I expect the friendship deleted and the mission back at zero");
        _gameDatabaseProviderMock.Verify(a => a.DeleteFriendshipAsync(FriendshipId), Times.Once());
        var reply = await response.ReadGameContentAsAsync<TestFriendMissionsResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(0);
    }

    [Theory(DisplayName = "Friend delete should refuse with the game's player not found code when the target is not a friend, such as ")]
    [InlineData(1000004)]
    [InlineData(1000005)]
    [InlineData(42)]
    public async Task Test2(long targetUserId)
    {
        When("I remove Angela, whom I only applied to, Hawk, a stranger, or an id that is not a player's");
        var response = await RemoveAsync(targetUserId);

        Then("I expect the player not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendPlayerNotFound",
            "No other player has this user id, or they are not a friend.",
            targetUserId == 42 ? "No other player has user id 42." : $"Player {targetUserId - 1_000_000} is not a friend of player 1.");
    }

    #region Helpers

    private Task<HttpResponseMessage> RemoveAsync(long targetUserId) => _httpClient.PostGameAsync(
        "/api/friend/delete", new TestFriendTargetRequestViewModel { TargetUserId = targetUserId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
