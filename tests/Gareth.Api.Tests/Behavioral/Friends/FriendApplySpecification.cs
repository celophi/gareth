using Gareth.Api.Tests.TestModels.Friends;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Friends;

public class FriendApplySpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const int MaxFriends = 10;

    private static readonly Guid NewId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private List<FriendshipDataModel> _friendships = Friendships();

    public FriendApplySpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock
            .Setup(a => a.InsertFriendshipAsync(It.IsAny<FriendshipDataModel>()))
            .ReturnsAsync(true);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync(DocumentSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(It.IsAny<int>())).Returns(MaxFriends);

        webApplicationFactory.Mock<IGuidProvider>().Setup(a => a.NewGuid()).Returns(NewId);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Friend apply should store a waiting application from the player to the other player")]
    public async Task Test1()
    {
        When("I apply to be Hawk's friend");
        var response = await ApplyAsync(UserIdOf(Hawk));

        Then("I expect the application accepted");
        response.ShouldBeOk();
        (await response.ReadGameContentAsAsync<TestFriendMissionsResponseViewModel>()).Code.Should().Be(0);

        Then("I expect a waiting application stored once for the pair of us");
        _gameDatabaseProviderMock.Verify(
            a => a.InsertFriendshipAsync(ItShould.Be(new FriendshipDataModel
            {
                Id = NewId.ToString("N"),
                Pair = $"{Defaults.AccountNumber}:{Hawk}",
                Applicant = Defaults.AccountNumber,
                Target = Hawk,
                AppliedAt = Defaults.UtcNowUnixSeconds,
                ApprovedAt = null,
            })),
            Times.Once());
    }

    [Theory(DisplayName = "Friend apply should refuse a second application between two players who are already friends or have one waiting, toward ")]
    [InlineData(Riesz)]
    [InlineData(Duran)]
    [InlineData(Angela)]
    public async Task Test2(long number)
    {
        When("I apply to Riesz, my friend, to Duran, who applied to me, or to Angela, whom I applied to");
        var response = await ApplyAsync(UserIdOf(number));

        Then("I expect the game's duplicated application code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendApplicationDuplicated",
            "These players are already friends, or an application between them is waiting.",
            $"Players {Defaults.AccountNumber} and {number} are already friends or have an application pending.");
        _gameDatabaseProviderMock.Verify(a => a.InsertFriendshipAsync(It.IsAny<FriendshipDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Friend apply should refuse with the game's player not found code when the target is ")]
    [InlineData(1000001)]
    [InlineData(1000099)]
    public async Task Test3(long targetUserId)
    {
        When("I apply to myself or to an unused id");
        var response = await ApplyAsync(targetUserId);

        Then("I expect the player not found code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendPlayerNotFound", "No other player has this user id, or they are not a friend.", $"No other player has user id {targetUserId}.");
    }

    [Fact(DisplayName = "Friend apply should refuse as duplicated when the other player applied to the player at the same moment")]
    public async Task Test4()
    {
        Given("the database already holds an application for the pair");
        _gameDatabaseProviderMock.Setup(a => a.InsertFriendshipAsync(It.IsAny<FriendshipDataModel>())).ReturnsAsync(false);

        When("I apply to Hawk");
        var response = await ApplyAsync(UserIdOf(Hawk));

        Then("I expect the duplicated application code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendApplicationDuplicated",
            "These players are already friends, or an application between them is waiting.",
            $"An application between players {Defaults.AccountNumber} and {Hawk} was made at the same time.");
    }

    [Fact(DisplayName = "Friend apply should refuse when the player has as many friends as their rank allows")]
    public async Task Test5()
    {
        Given("my rank allows one friend, and I have Riesz");
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(4)).Returns(1);

        When("I apply to Hawk");
        var response = await ApplyAsync(UserIdOf(Hawk));

        Then("I expect the game's own list full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendListFull", "This player has as many friends as their rank allows.", "Player 1 already has 1 friends, the most their rank allows.");
    }

    [Fact(DisplayName = "Friend apply should refuse when the player has as many applications waiting as their rank allows friends")]
    public async Task Test6()
    {
        Given("my rank allows one friend, and I have none but applied to Angela");
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(4)).Returns(1);
        _friendships = [Friendship("a-angela", Defaults.AccountNumber, Angela, isApproved: false)];

        When("I apply to Hawk");
        var response = await ApplyAsync(UserIdOf(Hawk));

        Then("I expect the game's own applications full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendApplicationsFull",
            "This player has sent as many friend applications as can wait at once.",
            "Player 1 already has 1 applications waiting.");
    }

    [Fact(DisplayName = "Friend apply should refuse when the other player has as many applications to answer as their rank allows friends")]
    public async Task Test7()
    {
        Given("Hawk's rank 2 allows one friend, and Lise applied to Hawk");
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(2)).Returns(1);
        _friendships = [Friendship("a-lise", Lise, Hawk, isApproved: false)];

        When("I apply to Hawk");
        var response = await ApplyAsync(UserIdOf(Hawk));

        Then("I expect the game's target applications full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendTargetApplicationsFull",
            "The other player has as many friend applications to answer as can wait at once.",
            "Player 5 already has 1 applications to answer.");
    }

    [Fact(DisplayName = "Friend apply should refuse when the other player has as many friends as their rank allows")]
    public async Task Test8()
    {
        Given("Hawk's rank 2 allows one friend, and Hawk is friends with Lise");
        _masterDataProviderMock.Setup(a => a.MaxFriendCountOf(2)).Returns(1);
        _friendships = [Friendship("f-lise", Lise, Hawk, isApproved: true)];

        When("I apply to Hawk");
        var response = await ApplyAsync(UserIdOf(Hawk));

        Then("I expect the game's target list full code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "FriendTargetListFull",
            "The other player has as many friends as their rank allows.",
            "Player 5 already has 1 friends, the most their rank allows.");
    }

    #region Helpers

    private Task<HttpResponseMessage> ApplyAsync(long targetUserId) => _httpClient.PostGameAsync(
        "/api/friend/apply", new TestFriendTargetRequestViewModel { TargetUserId = targetUserId, Hdr = Defaults.Hdr }, Defaults.PlayerId);

    #endregion
}
