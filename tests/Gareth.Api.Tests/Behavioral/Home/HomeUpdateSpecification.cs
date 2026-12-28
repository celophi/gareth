using Gareth.Api.Tests.TestModels.Home;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;
using static Gareth.Api.Tests.Common.TestMissionMasterData;

namespace Gareth.Api.Tests.Behavioral.Home;

public class HomeUpdateSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long GiftedMasterCharacterId = 600200001001;
    private const long OverPossessionReasonId = 430000000001;
    private const long TicketId = 1080002;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Quilta",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private List<FriendshipDataModel> _friendships = [];

    private readonly TestDummyParameterRequestViewModel _request = new()
    {
        DummyParameter = 0,
        Hdr = Defaults.Hdr,
    };

    public HomeUpdateSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);
        _gameDatabaseProviderMock
            .Setup(a => a.ListFriendshipsAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => [.. _friendships.Where(friendship => friendship.Applicant == number || friendship.Target == number)]);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Home update should return the player's status and no gifts, missions or friend applications")]
    public async Task Test1()
    {
        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect the player's status and empty lists");
        await response.ShouldBeOkWithGameResponseAsync(new TestHomeUpdateResponseViewModel
        {
            Code = 0,
            UserStatus = ExpectedViewModels.StarterUserStatus("Quilta"),
            Gifts = [],
            Missions = [],
            ReceiveFriendApplicationsCount = 0,
        });
    }

    [Fact(DisplayName = "Home update should return bad request when no player has the user id")]
    public async Task Test2()
    {
        Given("no player has the user id");
        _player = default;

        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Home update should count the friend applications waiting for the player's answer")]
    public async Task Test3()
    {
        Given("two applications to me, one from me and one friendship");
        _friendships =
        [
            Friendship("a", 7, Defaults.AccountNumber, isApproved: false),
            Friendship("b", 8, Defaults.AccountNumber, isApproved: false),
            Friendship("c", Defaults.AccountNumber, 9, isApproved: false),
            Friendship("d", 10, Defaults.AccountNumber, isApproved: true),
        ];

        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect the two waiting for me counted for the badge");
        response.ShouldBeOk();
        (await response.ReadGameContentAsAsync<TestHomeUpdateResponseViewModel>()).ReceiveFriendApplicationsCount.Should().Be(2);
    }

    [Fact(DisplayName = "Home update should count the player's friends toward the friend missions, so a friend who accepted elsewhere counts at once")]
    public async Task Test4()
    {
        Given("Riesz accepted my application while I was away, and my friend mission was not counted yet");
        GivenMyFriendsAndAFriendMission();

        When("I come back to the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect Duran's application on the badge and the friend mission saved at one friend");
        response.ShouldBeOk();
        (await response.ReadGameContentAsAsync<TestHomeUpdateResponseViewModel>()).ReceiveFriendApplicationsCount.Should().Be(1);
        _player!.Missions.Should().ContainEquivalentOf(Record(CountedMissionId, 1, MissionStatus.Progress));
    }

    [Fact(DisplayName = "Home update should save nothing on a later visit the same day when no friend has come or gone")]
    public async Task Test5()
    {
        Given("I already came back to the home screen once today, which counted Riesz, my one friend");
        GivenMyFriendsAndAFriendMission();
        (await UpdateHomeAsync()).ShouldBeOk();
        _gameDatabaseProviderMock.Invocations.Clear();

        When("I come back to the home screen again");
        var response = await UpdateHomeAsync();

        Then("I expect the home screen answered without saving my player");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Home update should list the gifts not yet received")]
    public async Task Test6()
    {
        Given("two gifts waiting and one already received");
        _player = _player! with
        {
            Gifts =
            [
                new GiftDataModel { GiftId = "g00000001", RewardType = 3, ItemId = GiftedMasterCharacterId, ItemCount = 1, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
                new GiftDataModel { GiftId = "g00000002", RewardType = 2, ItemId = TicketId, ItemCount = 2, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 60 },
                new GiftDataModel { GiftId = "g00000003", RewardType = 2, ItemId = TicketId, ItemCount = 1, MasterReasonId = OverPossessionReasonId, RegisteredAt = Defaults.UtcNowUnixSeconds - 120, ReceivedAt = Defaults.UtcNowUnixSeconds - 90 },
            ],
        };

        When("I update the home screen");
        var response = await UpdateHomeAsync();

        Then("I expect two gifts");
        var body = await response.ReadGameContentAsAsync<TestHomeUpdateResponseViewModel>();
        body.Gifts.Should().HaveCount(2);
    }

    #region Helpers

    private void GivenMyFriendsAndAFriendMission()
    {
        _player = Players().Single(player => player.Number == Defaults.AccountNumber) with { Missions = [] };
        _friendships = Friendships();
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.FriendCount);
    }

    private Task<HttpResponseMessage> UpdateHomeAsync() =>
        _httpClient.PostGameAsync("/api/home/update", _request, Defaults.PlayerId);

    #endregion
}
