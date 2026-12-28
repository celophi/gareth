using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestStartSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 1101001;
    private const long EpisodeId = 1101;
    private const long CandyDropGroupId = 2017002;
    private const long CandyDropId = 2017002001;
    private const long CandyDropRewardGroupId = 703;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private QuestChapterMasterInfo _questChapter = new(ChapterId, EpisodeId, 10, 100, 50, 300, 0, 0, 0, 0);

    private List<QuestCampaignMasterInfo> _campaigns = [];

    private readonly TestQuestStartRequestViewModel _request = new()
    {
        MasterQuestChapterId = ChapterId,
        Enemies = [],
        IsRetry = false,
        Hdr = Defaults.Hdr,
    };

    public QuestStartSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(() => _questChapter);
        _masterDataProviderMock
            .Setup(a => a.QuestCampaignsOf(It.IsAny<long>(), It.IsAny<long>()))
            .Returns(() => _campaigns);
        _masterDataProviderMock
            .Setup(a => a.MaxStaminaOf(It.IsAny<int>(), It.IsAny<bool>()))
            .Returns((int rankLevel, bool isEvent) => isEvent ? 30 : 20);
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf(It.IsAny<string>()))
            .Returns((string defineName) => defineName.EndsWith("RECOVERY_TIME", StringComparison.Ordinal) ? 300 : 0);
        _masterDataProviderMock
            .Setup(a => a.QuestDropsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == CandyDropGroupId
                ? [new QuestDropMasterInfo(CandyDropId, CandyDropGroupId, 1, 10000, CandyDropRewardGroupId)]
                : []);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == CandyDropRewardGroupId
                ? [new QuestRewardMasterInfo(7103, CandyDropRewardGroupId, RewardType.Item, 1010001, 1)]
                : []);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(0);



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest start should return an unplayed chapter and the player's status when the chapter was never played")]
    public async Task Test1()
    {
        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect a chapter with no plays that never expires, and the rank's stamina less the chapter's cost");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        response.ShouldBeOk();
        body.Should().BeEquivalentTo(new TestQuestStartResponseViewModel
        {
            Code = 0,
            QuestChapter = new TestQuestChapterViewModel
            {
                MasterQuestChapterId = ChapterId,
                MasterQuestEpisodeId = EpisodeId,
                ClearedMasterQuestMissionIds = [],
                MasterTreasureChestIds = [],
                PlayCount = 0,
                ClearCount = 0,
                ClearTime = 0,
                ExpiredAt = 0,
            },
            UserStatus = ExpectedViewModels.StarterUserStatus() with
            {
                Stamina = new TestStaminaViewModel
                {
                    Quantity = 10,
                    MaxQuantity = 20,
                    LastUpdatedTime = Defaults.UtcNowUnixSeconds,
                    RecoveryCountByGem = 0,
                    RecoveryCountByItem = 0,
                    LastStaminaRecoveredAt = 0,
                },
                EventStamina = new TestStaminaViewModel
                {
                    Quantity = 30,
                    MaxQuantity = 30,
                    LastUpdatedTime = Defaults.UtcNowUnixSeconds,
                    RecoveryCountByGem = 0,
                    RecoveryCountByItem = 0,
                    LastStaminaRecoveredAt = 0,
                },
            },
            Tickets = [],
            Items = [],
            Enemies = [],
        });
    }

    [Fact(DisplayName = "Quest start should return the chapter's stored play count, clear count and best clear time")]
    public async Task Test2()
    {
        Given("the player has played the chapter three times and cleared it twice");
        _player = _player! with
        {
            QuestChapters =
            [
                new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 3, ClearCount = 2, ClearTime = 4200 },
                new QuestChapterDataModel { MasterQuestChapterId = ChapterId + 1, PlayCount = 9, ClearCount = 9, ClearTime = 1 },
            ],
        };

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the stored record of that chapter only");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.QuestChapter.Should().BeEquivalentTo(
            new TestQuestChapterViewModel
            {
                MasterQuestChapterId = ChapterId,
                MasterQuestEpisodeId = EpisodeId,
                ClearedMasterQuestMissionIds = [],
                MasterTreasureChestIds = [],
                PlayCount = 3,
                ClearCount = 2,
                ClearTime = 4200,
                ExpiredAt = 0,
            });
    }

    [Fact(DisplayName = "Quest start should look up the chapter's episode in the master data")]
    public async Task Test3()
    {
        When("I start the quest");
        await StartQuestAsync();

        Then("I expect the master data to have been asked for the requested chapter");
        _masterDataProviderMock.Verify(a => a.GetQuestChapter(ChapterId), Times.AtLeastOnce());
    }

    [Fact(DisplayName = "Quest start should echo the enemies with the drops the client sent replaced by none when the enemies have no drop group")]
    public async Task Test4()
    {
        Given("the client sends two enemies, one of them with drops");
        _request.Enemies =
        [
            JsonNode.Parse("""{"masterEnemyId":1,"masterQuestDropIds":[7,8]}"""),
            JsonNode.Parse("""{"masterEnemyId":2}"""),
        ];

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the same enemies back with no drops");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.Enemies.Select(enemy => enemy.GetRawText()).Should().Equal(
            """{"masterEnemyId":1,"masterQuestDropIds":[]}""",
            """{"masterEnemyId":2,"masterQuestDropIds":[]}""");
    }

    [Fact(DisplayName = "Quest start should answer a null enemy as an enemy with no drops")]
    public async Task Test5()
    {
        Given("the client sends a null enemy");
        _request.Enemies = [null];

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect an enemy object with no drops");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.Enemies.Select(enemy => enemy.GetRawText()).Should().Equal("""{"masterQuestDropIds":[]}""");
    }

    [Fact(DisplayName = "Quest start should answer an empty enemy list when the client sends no enemies")]
    public async Task Test6()
    {
        Given("the client sends no enemies field");
        _request.Enemies = null;

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect enemies to be an empty array and no field to be null");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.Enemies.Should().BeEmpty();
        await response.ShouldContainNoNullsAsync();
    }

    [Fact(DisplayName = "Quest start should return bad request when no player has the user id")]
    public async Task Test7()
    {
        Given("no player has the user id");
        _player = default;

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Quest start should send the drops rolled for each enemy that has a drop group, and save them as the battle in progress")]
    public async Task Test8()
    {
        Given("the client sends an enemy with the candy's drop group, with a defeat count left over from the last battle, and one without a group");
        _request.Enemies =
        [
            JsonNode.Parse("""{"enemyId":5,"masterEnemyId":1201001,"masterQuestDropGroupId":2017002,"masterQuestDropIds":null,"defeatCount":3}"""),
            JsonNode.Parse("""{"enemyId":6,"masterEnemyId":1201002,"masterQuestDropGroupId":0}"""),
        ];

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the candy drop for the first enemy and none for the second, with everything else as sent");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.Enemies.Select(enemy => enemy.GetRawText()).Should().Equal(
            """{"enemyId":5,"masterEnemyId":1201001,"masterQuestDropGroupId":2017002,"masterQuestDropIds":[2017002001],"defeatCount":3}""",
            """{"enemyId":6,"masterEnemyId":1201002,"masterQuestDropGroupId":0,"masterQuestDropIds":[]}""");

        Then("I expect the battle in progress to have been saved with the drop");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.QuestBattle!.MasterQuestChapterId == ChapterId
                && player.QuestBattle.Enemies.Single().EnemyId == 5
                && player.QuestBattle.Enemies.Single().MasterQuestDropIds.SequenceEqual(new[] { CandyDropId }))),
            Times.Once());
    }

    [Fact(DisplayName = "Quest start should replace the battle in progress, so drops of a battle that was never finished are not paid later")]
    public async Task Test9()
    {
        Given("a battle in progress on another quest");
        _player = _player! with
        {
            QuestBattle = new()
            {
                MasterQuestChapterId = ChapterId + 1,
                Enemies = [new() { EnemyId = 5, MasterQuestDropIds = [CandyDropId] }],
            },
        };

        When("I start the quest with no enemies that drop");
        await StartQuestAsync();

        Then("I expect the new battle, with no drops, to have been saved in its place");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.QuestBattle!.MasterQuestChapterId == ChapterId && player.QuestBattle.Enemies.Count == 0)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest start should take the cost from the stamina that has come back since it was last spent, and save it")]
    public async Task Test10()
    {
        Given("a player who had 2 stamina 41 minutes ago, so 8 more have come back, one every five minutes");
        var spentAt = Defaults.UtcNow.AddMinutes(-41);
        _player = _player! with { Stamina = new StaminaDataModel { Quantity = 2, LastUpdatedAt = spentAt.ToUnixTimeSeconds() } };

        When("I start the quest, which costs 10");
        var response = await StartQuestAsync();

        Then("I expect 0 left, with the minute toward the next point kept");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.UserStatus.Stamina.Should().Be(new TestStaminaViewModel
        {
            Quantity = 0,
            MaxQuantity = 20,
            LastUpdatedTime = spentAt.AddMinutes(40).ToUnixTimeSeconds(),
            RecoveryCountByGem = 0,
            RecoveryCountByItem = 0,
            LastStaminaRecoveredAt = 0,
        });
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Stamina!.Quantity == 0 && player.Stamina.LastUpdatedAt == spentAt.AddMinutes(40).ToUnixTimeSeconds())),
            Times.Once());
    }

    [Fact(DisplayName = "Quest start should refuse a quest that costs more stamina than the player has, and save nothing")]
    public async Task Test11()
    {
        Given("a player with 9 stamina");
        _player = _player! with { Stamina = new StaminaDataModel { Quantity = 9, LastUpdatedAt = Defaults.UtcNowUnixSeconds } };

        When("I start the quest, which costs 10");
        var response = await StartQuestAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "StaminaInsufficient", "The player does not have enough stamina.", $"Chapter {ChapterId} costs 10 stamina; the player has 9.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Quest start should charge nothing for a retry")]
    public async Task Test12()
    {
        Given("a player with 9 stamina who retries the quest");
        _player = _player! with { Stamina = new StaminaDataModel { Quantity = 9, LastUpdatedAt = Defaults.UtcNowUnixSeconds } };
        _request.IsRetry = true;

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the 9 stamina kept");
        response.ShouldBeOk();
        (await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>()).UserStatus.Stamina.Quantity.Should().Be(9);
    }

    [Theory(DisplayName = "Quest start should charge ")]
    [InlineData("event stamina for an episode that uses it", QuestChapterMasterInfo.EventStaminaType, false, 20, 20)]
    [InlineData("half for a campaign that is on", QuestChapterMasterInfo.NormalStaminaType, true, 15, 30)]
    [InlineData("in full for a campaign that is over", QuestChapterMasterInfo.NormalStaminaType, false, 10, 30)]
    public async Task Test13(string _, int staminaType, bool campaignOpen, int normalLeft, int eventLeft)
    {
        Given("the chapter's stamina type and a campaign at half the cost");
        _questChapter = _questChapter with { StaminaType = staminaType };
        var window = campaignOpen
            ? new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(-1), Defaults.UtcNow.UtcDateTime.AddDays(1), false)
            : new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(-9), Defaults.UtcNow.UtcDateTime.AddDays(-1), false);
        _campaigns = [new QuestCampaignMasterInfo(EpisodeId, 0, 5000, window)];

        When("I start the quest, which costs 10");
        var response = await StartQuestAsync();

        Then("I expect the stamina left of each kind");
        var status = (await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>()).UserStatus;
        status.Stamina.Quantity.Should().Be(normalLeft);
        status.EventStamina.Quantity.Should().Be(eventLeft);
    }

    [Fact(DisplayName = "Quest start should send the quest's tries when the quest has a daily limit")]
    public async Task Test14()
    {
        Given("a quest with three tries a day, one used today");
        _masterDataProviderMock
            .Setup(a => a.FindPlayLimit(EpisodeId))
            .Returns(new EpisodePlayLimitMasterInfo(EpisodeId, 3, PlayCountReset.Daily));
        _player = _player! with
        {
            EpisodeTickets = [new EpisodeTicketDataModel { MasterQuestEpisodeId = EpisodeId, ConsumedCount = 1, LastConsumedAt = Defaults.UtcNowUnixSeconds }],
        };

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the ticket with one try used");
        var tickets = (await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>()).Tickets;
        tickets.Should().ContainSingle().Which.Should().Be(
            new TestQuestEpisodeTicketViewModel
            {
                MasterQuestEpisodeId = EpisodeId,
                ConsumedTicketCount = 1,
                ChargedTicketCount = 0,
                ChargedCount = 0,
                LastConsumedAt = Defaults.UtcNowUnixSeconds,
                LastChargedAt = 0,
            });
    }

    [Fact(DisplayName = "Quest start should refuse a quest whose tries are used up until it resets, with the game's error code")]
    public async Task Test15()
    {
        Given("a quest with three tries a day, all used today");
        _masterDataProviderMock
            .Setup(a => a.FindPlayLimit(EpisodeId))
            .Returns(new EpisodePlayLimitMasterInfo(EpisodeId, 3, PlayCountReset.Daily));
        _player = _player! with
        {
            EpisodeTickets = [new EpisodeTicketDataModel { MasterQuestEpisodeId = EpisodeId, ConsumedCount = 3, LastConsumedAt = Defaults.UtcNowUnixSeconds }],
        };

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect no tries left, and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EpisodeNoTriesLeft", "No tries are left for this quest until it resets.", $"No tries are left for episode {EpisodeId} until it resets.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Quest start should refuse a quest of an event that is not open")]
    public async Task Test16()
    {
        Given("the quest's event has closed");
        _masterDataProviderMock
            .Setup(a => a.EventOfEpisode(EpisodeId))
            .Returns(new EventMasterInfo(320000001001, EpisodeId, 1, true, ReleaseWindow.Never, ReleaseWindow.Never));

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the event closed");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "EventClosed", "This event is not open.", "Event 320000001001 isn't open.");
    }

    [Theory(DisplayName = "Quest start should roll each drop group ")]
    [InlineData("twice while a campaign doubling the drop trials is on", true, new[] { CandyDropId, CandyDropId })]
    [InlineData("once when that campaign is over", false, new[] { CandyDropId })]
    public async Task Test17(string _, bool campaignOpen, long[] expectedDropIds)
    {
        Given("an enemy with the candy's drop group, and a campaign with a drop trial ratio of 20000");
        _request.Enemies = [JsonNode.Parse("""{"enemyId":5,"masterQuestDropGroupId":2017002}""")];
        var window = campaignOpen
            ? new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(-1), Defaults.UtcNow.UtcDateTime.AddDays(1), false)
            : new ReleaseWindow(Defaults.UtcNow.UtcDateTime.AddDays(-9), Defaults.UtcNow.UtcDateTime.AddDays(-1), false);
        _campaigns = [new QuestCampaignMasterInfo(0, ChapterId, QuestCampaignMasterInfo.FullRatio, window, 20000)];

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the candy dropped once for each trial");
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.Enemies.Select(enemy => enemy.GetRawText()).Should().Equal(
            $$"""{"enemyId":5,"masterQuestDropGroupId":2017002,"masterQuestDropIds":[{{string.Join(',', expectedDropIds)}}]}""");
    }

    [Fact(DisplayName = "Quest start should record the friend whose helper came along, so the picker greys them out for the rest of the game day")]
    public async Task Test18()
    {
        Given("Riesz is my friend and Duran only has an application waiting, and the quest names both as helpers, plus an entry with no user id and one with a user id that names no player");
        _gameDatabaseProviderMock
            .Setup(a => a.ListFriendshipsAsync(Defaults.AccountNumber))
            .ReturnsAsync(
            [
                new FriendshipDataModel { Id = "a", Pair = "1:2", Applicant = 1, Target = 2, AppliedAt = Defaults.RegisteredAtUnixSeconds, ApprovedAt = Defaults.RegisteredAtUnixSeconds },
                new FriendshipDataModel { Id = "b", Pair = "1:3", Applicant = 3, Target = 1, AppliedAt = Defaults.RegisteredAtUnixSeconds },
            ]);
        _request.FriendSupporters =
        [
            JsonNode.Parse("""{"userId":1000002,"attribute":4,"supportCount":0,"characters":[{"characterId":"c00000003"}]}"""),
            JsonNode.Parse("""{"userId":1000003,"attribute":4}"""),
            JsonNode.Parse("""{"attribute":2}"""),
            JsonNode.Parse("""{"userId":7}"""),
        ];

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the quest started and one use of Riesz's helper saved for now, and nothing for Duran, who is not a friend");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.HelperUses.Single().Friend == 2
                && player.HelperUses.Single().Count == 1
                && player.HelperUses.Single().LastUsedAt == Defaults.UtcNowUnixSeconds)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest start should not read friendships when no helper came along")]
    public async Task Test19()
    {
        When("I start the quest without a helper");
        var response = await StartQuestAsync();

        Then("I expect the quest started without a look at my friends");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(a => a.ListFriendshipsAsync(It.IsAny<long>()), Times.Never());
    }

    [Fact(DisplayName = "Quest start should keep the party, boost items, every enemy and the helper's attribute, so the battle can be resumed")]
    public async Task Test20()
    {
        Given("I picked party 3 and Riesz's Fire helper, and the quest has two enemies and a boost item");
        _player = _player! with { SelectedPartyId = 3 };
        _gameDatabaseProviderMock
            .Setup(a => a.ListFriendshipsAsync(Defaults.AccountNumber))
            .ReturnsAsync([new FriendshipDataModel { Id = "a", Pair = "1:2", Applicant = 1, Target = 2, AppliedAt = Defaults.RegisteredAtUnixSeconds, ApprovedAt = Defaults.RegisteredAtUnixSeconds }]);
        _request.BoostItemIds = [3001];
        _request.Enemies =
        [
            JsonNode.Parse("""{"enemyId":1,"masterEnemyId":700205073001,"masterQuestDropGroupId":0,"masterQuestDropIds":null,"damage":0,"isRandom":false,"appearCount":0,"defeatCount":0}"""),
            JsonNode.Parse("""{"enemyId":2,"masterEnemyId":700205073002,"masterQuestDropGroupId":0,"masterQuestDropIds":null,"damage":0,"isRandom":true,"appearCount":2,"defeatCount":0}"""),
        ];
        _request.FriendSupporters = [JsonNode.Parse("""{"userId":1000002,"attribute":4}""")];

        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect the battle saved with all of it");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.QuestBattle!.PartyId == 3
                && player.QuestBattle.BoostItemIds.SequenceEqual(new long[] { 3001 })
                && player.QuestBattle.Roster.Count == 2
                && player.QuestBattle.Roster[1].MasterEnemyId == 700205073002
                && player.QuestBattle.Roster[1].IsRandom
                && player.QuestBattle.Roster[1].AppearCount == 2
                && player.QuestBattle.Helpers.Single().Friend == 2
                && player.QuestBattle.Helpers.Single().Attribute == 4)),
            Times.Once());
    }

    #region Helpers

    private Task<HttpResponseMessage> StartQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/start", _request, Defaults.PlayerId);

    #endregion
}
