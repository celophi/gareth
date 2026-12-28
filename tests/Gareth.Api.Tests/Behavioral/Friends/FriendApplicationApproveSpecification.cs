using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendApplicationApproveSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const string NotFoundDescription = "No friend application with this id is waiting for this player.";

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    public FriendApplicationApproveSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Friend application approve should make the applicant a friend and move the friend missions")]
    public async Task Test1()
    {
        When("I approve Duran's application");
        var response = await AnswerAsync("approve", ReceivedId);

        Then("I expect the application approved now");
        _gameDatabaseProviderMock.Verify(a => a.ApproveFriendshipAsync(ReceivedId, Defaults.UtcNowUnixSeconds), Times.Once());

        Then("I expect the friend mission at two friends, Riesz and Duran, reported and saved");
        var reply = await response.ReadGameContentAsAsync<TestFriendMissionsResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(2);
        Me().Missions.Should().ContainEquivalentOf(Record(CountedMissionId, 2, MissionStatus.Progress));
    }

    [Theory(DisplayName = "Friend application approve should refuse an id that is not an application waiting for the player, such as ")]
    [InlineData("missing")]
    [InlineData(SentId)]
    [InlineData(FriendshipId)]
    public async Task Test2(string applicationId)
    {
        When("I approve an unknown id, my own application, or a friendship");
        var response = await AnswerAsync("approve", applicationId);

        Then("I expect the game's application not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendApplicationNotFound", NotFoundDescription, $"Player 1 has no application {applicationId} waiting.");
    }

    [Fact(DisplayName = "Friend application approve should refuse when the player has as many friends as their rank allows")]
    public async Task Test3()
    {
        Given("my rank 4 allows one friend, and I have Riesz");
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(4)).Returns(1);

        When("I approve Duran's application");
        var response = await AnswerAsync("approve", ReceivedId);

        Then("I expect the game's own list full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendListFull", "This player has as many friends as their rank allows.", "Player 1 already has 1 friends, the most their rank allows.");
    }

    [Fact(DisplayName = "Friend application approve should refuse when the applicant has as many friends as their rank allows")]
    public async Task Test4()
    {
        Given("Duran's rank 40 allows one friend, and Duran is friends with Lise");
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(40)).Returns(1);
        _friendships.Add(Friendship("f-lise", Duran, Lise, isApproved: true));

        When("I approve Duran's application");
        var response = await AnswerAsync("approve", ReceivedId);

        Then("I expect the game's target list full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendTargetListFull",
            "The other player has as many friends as their rank allows.",
            "Player 3 already has 1 friends, the most their rank allows.");
    }

    [Fact(DisplayName = "Friend application approve should refuse when Duran withdrew the application at the same moment")]
    public async Task Test5()
    {
        Given("the application is gone when the approval is written");
        _gameDatabaseProviderMock.Setup(a => a.ApproveFriendshipAsync(It.IsAny<string>(), It.IsAny<long>())).ReturnsAsync(false);

        When("I approve Duran's application");
        var response = await AnswerAsync("approve", ReceivedId);

        Then("I expect the application not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendApplicationNotFound", NotFoundDescription, $"Friend application {ReceivedId} was answered or withdrawn at the same time.");
    }

    #region Helpers

    private PlayerDataModel Me() => _players.Single(player => player.Number == Defaults.AccountNumber);

    private Task<HttpResponseMessage> AnswerAsync(string answer, string applicationId) => _httpClient.PostGameAsync(
        $"/api/friend/application/{answer}",
        new TestFriendApplicationRequestViewModel { ApplicationId = applicationId, Hdr = Defaults.Hdr },
        Defaults.PlayerId);

    #endregion
}
