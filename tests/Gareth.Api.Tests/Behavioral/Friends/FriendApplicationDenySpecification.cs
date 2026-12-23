using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendApplicationDenySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string NotFoundDescription = "No friend application with this id is waiting for this player.";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    public FriendApplicationDenySpecification(WebApplicationFactoryFixture webApplicationFactory)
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
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(It.IsAny<int>())).Returns(10);
        _masterDataProviderMock.Setup(a => a.DefineValueOf(Defines.FriendMaxCount)).Returns(40);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Friend application deny should delete the application waiting for the player")]
    public async Task Test1()
    {
        When("I deny Duran's application");
        var response = await AnswerAsync("deny", ReceivedId);

        Then("I expect it accepted and the application deleted");
        await response.ShouldBeOkWithGameResponseAsync(new Gareth.Api.Friends.FriendAnswerResponseViewModel(0));
        _gameDatabaseProviderMock.Verify(a => a.DeleteFriendshipAsync(ReceivedId), Times.Once());
    }

    [Fact(DisplayName = "Friend application deny should refuse the player's own application")]
    public async Task Test2()
    {
        When("I deny my own application to Angela");
        var response = await AnswerAsync("deny", SentId);

        Then("I expect the application not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendApplicationNotFound", NotFoundDescription, $"Player 1 has no application {SentId} waiting.");
        _gameDatabaseProviderMock.Verify(a => a.DeleteFriendshipAsync(It.IsAny<string>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> AnswerAsync(string answer, string applicationId) => _httpClient.PostGameAsync(
        $"/api/friend/application/{answer}",
        new TestFriendApplicationRequestViewModel { ApplicationId = applicationId, Hdr = Defaults.Hdr },
        Defaults.PlayerId);

    #endregion
}
