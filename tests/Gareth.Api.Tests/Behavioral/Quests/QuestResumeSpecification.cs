using System.Text.Json.Nodes;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestFriends;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestResumeSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 1101001;
    private const long EpisodeId = 1101;
    private const int Fire = 4;
    private const string HelperCharacterId = "c00000003";

    private readonly HttpClient _httpClient;
    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly List<PlayerDataModel> _players = Players();
    private readonly List<FriendshipDataModel> _friendships = Friendships();

    private readonly TestUserGetsRequestViewModel _userGets = new() { Hdr = Defaults.Hdr };

    private readonly TestQuestStartRequestViewModel _questStart = new()
    {
        MasterQuestChapterId = ChapterId,
        BoostItemIds = [3001],
        Enemies =
        [
            JsonNode.Parse("""{"enemyId":1,"masterEnemyId":700205073001,"masterQuestDropGroupId":0,"masterQuestDropIds":null,"damage":0,"isRandom":false,"appearCount":0,"defeatCount":0}"""),
            JsonNode.Parse("""{"enemyId":2,"masterEnemyId":700205073002,"masterQuestDropGroupId":0,"masterQuestDropIds":null,"damage":0,"isRandom":true,"appearCount":2,"defeatCount":0}"""),
        ],
        FriendSupporters = [JsonNode.Parse($$"""{"userId":{{UserIdOf(Riesz)}},"attribute":{{Fire}}}""")],
        IsRetry = false,
        Hdr = Defaults.Hdr,
    };

    public QuestResumeSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.SetUpFriends(() => _players, () => _friendships);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(new QuestChapterMasterInfo(ChapterId, EpisodeId, 0, 0, 0, 0, 0, 0, 0, 0));
        _masterDataProviderMock
            .Setup(a => a.QuestCampaignsOf(It.IsAny<long>(), It.IsAny<long>()))
            .Returns([]);

        var riesz = _players.FindIndex(player => player.Number == Riesz);
        _players[riesz] = _players[riesz] with
        {
            Characters =
            [
                new CharacterDataModel
                {
                    CharacterId = HelperCharacterId,
                    MasterCharacterId = 600100140001,
                    Rarity = 4,
                    Level = 30,
                    RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                },
            ],
            CharacterSequence = 3,
            SupportSlots = [new SupportPartySlotDataModel { Attribute = Fire, CharacterId = HelperCharacterId }],
        };

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest start should keep the party, boost items, every enemy and the helper's attribute, so the battle can be resumed")]
    public async Task Test1()
    {
        Given("I picked party 3 and Riesz's Fire helper");
        Me(me => me with { SelectedPartyId = 3 });

        When("I start the quest with two enemies and a boost item");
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
                && player.QuestBattle.Helpers.Single().Friend == Riesz
                && player.QuestBattle.Helpers.Single().Attribute == Fire)),
            Times.Once());
    }

    [Fact(DisplayName = "User gets should send the battle in progress as a quest status, so the game offers to resume it after a restart")]
    public async Task Test2()
    {
        Given("a battle in progress on party 3, with a revive used, two enemies, a drop on the second, and Riesz's Fire helper");
        Me(me => me with { QuestBattle = BattleInProgress(Riesz) });

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect one quest status with the chapter, its episode, the party, the boosts, the revive, every enemy with its drops, and Riesz's helper");
        response.ShouldBeOk();
        var statuses = (await response.ReadGameJsonAsync()).GetProperty("questStatuses");
        statuses.GetArrayLength().Should().Be(1);
        var status = statuses[0];
        status.GetProperty("masterQuestChapterId").GetInt64().Should().Be(ChapterId);
        status.GetProperty("masterQuestEpisodeId").GetInt64().Should().Be(EpisodeId);
        status.GetProperty("partyId").GetInt32().Should().Be(3);
        status.GetProperty("boostItemIds").GetRawText().Should().Be("[3001]");
        status.GetProperty("continueCount").GetInt32().Should().Be(1);
        status.GetProperty("enemies").GetRawText().Should().Be(
            """[{"enemyId":1,"masterEnemyId":700205073001,"masterQuestDropGroupId":0,"masterQuestDropIds":[],"damage":0,"isRandom":false,"appearCount":0,"defeatCount":0},"""
            + """{"enemyId":2,"masterEnemyId":700205073002,"masterQuestDropGroupId":2017002,"masterQuestDropIds":[2017002001],"damage":0,"isRandom":true,"appearCount":2,"defeatCount":0}]""");
        var helper = status.GetProperty("friendSupporters").EnumerateArray().Single();
        helper.GetProperty("userId").GetInt64().Should().Be(UserIdOf(Riesz));
        helper.GetProperty("attribute").GetInt32().Should().Be(Fire);
        helper.GetProperty("characters")[0].GetProperty("characterId").GetString().Should().Be(HelperCharacterId);
        status.GetProperty("questMultiRoomId").GetString().Should().BeEmpty();
        status.GetProperty("assetHash").GetString().Should().BeEmpty();
    }

    [Fact(DisplayName = "User gets should leave out a helper who is no longer a friend when it sends the battle in progress")]
    public async Task Test3()
    {
        Given("a battle in progress with Duran's helper, though Duran is only an application");
        Me(me => me with { QuestBattle = BattleInProgress(Duran) });

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the battle with no helper");
        response.ShouldBeOk();
        var status = (await response.ReadGameJsonAsync()).GetProperty("questStatuses")[0];
        status.GetProperty("friendSupporters").GetArrayLength().Should().Be(0);
    }

    [Theory(DisplayName = "User gets should send no quest status when ")]
    [InlineData("no battle is in progress", false)]
    [InlineData("the battle was started on an older server that kept no enemy list", true)]
    public async Task Test4(string _, bool hasOldBattle)
    {
        Given("a player with no battle, or an old one that only kept its drops");
        Me(me => me with
        {
            QuestBattle = hasOldBattle
                ? new QuestBattleDataModel { MasterQuestChapterId = ChapterId, Enemies = [new QuestEnemyDropsDataModel { EnemyId = 2, MasterQuestDropIds = [2017002001] }] }
                : null,
        });

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect no quest status, so the game goes straight home");
        response.ShouldBeOk();
        (await response.ReadGameJsonAsync()).GetProperty("questStatuses").GetArrayLength().Should().Be(0);
    }

    [Fact(DisplayName = "Quest cancel should end the battle in progress, so a declined resume is not offered again")]
    public async Task Test5()
    {
        Given("a battle in progress");
        Me(me => me with { QuestBattle = BattleInProgress(Riesz) });

        When("I decline to resume it");
        var response = await _httpClient.PostGameAsync("/api/quest/cancel", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the battle gone from the saved player");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.QuestBattle == null)), Times.Once());
    }

    [Fact(DisplayName = "User gets should send the power of the helper in the battle in progress, worked out from the game's stats")]
    public async Task Test6()
    {
        Given("a battle in progress with Riesz's Fire helper, whose character has 2,200 HP in the game data");
        Me(me => me with { QuestBattle = BattleInProgress(Riesz) });
        _masterDataProviderMock.SetUpPower(600100140001, 2200);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the helper to show 2,200 power");
        var status = (await response.ReadGameJsonAsync()).GetProperty("questStatuses")[0];
        status.GetProperty("friendSupporters")[0].GetProperty("score").GetInt64().Should().Be(2200);
    }

    #region Helpers

    private void Me(Func<PlayerDataModel, PlayerDataModel> change)
    {
        var me = _players.FindIndex(player => player.Number == Defaults.AccountNumber);
        _players[me] = change(_players[me]);
    }

    private static QuestBattleDataModel BattleInProgress(long helper) => new()
    {
        MasterQuestChapterId = ChapterId,
        Enemies = [new QuestEnemyDropsDataModel { EnemyId = 2, MasterQuestDropIds = [2017002001] }],
        ContinueCount = 1,
        PartyId = 3,
        BoostItemIds = [3001],
        Roster =
        [
            new QuestEnemyDataModel { EnemyId = 1, MasterEnemyId = 700205073001 },
            new QuestEnemyDataModel { EnemyId = 2, MasterEnemyId = 700205073002, MasterQuestDropGroupId = 2017002, IsRandom = true, AppearCount = 2 },
        ],
        Helpers = [new QuestHelperDataModel { Friend = helper, Attribute = Fire }],
    };

    private Task<HttpResponseMessage> StartQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/start", _questStart, Defaults.PlayerId);

    private Task<HttpResponseMessage> GetUserAsync() =>
        _httpClient.PostGameAsync("/api/user/gets", _userGets, Defaults.PlayerId);

    #endregion
}
