using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCoopRooms;

namespace Gareth.Api.Tests.Behavioral.Coop;

public class QuestMultiStartSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly List<CoopRoomDataModel> _rooms = [Room(host: 2)];

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        SelectedPartyId = 3,
        SelectedMultiPartyId = 2,
    };

    private QuestChapterMasterInfo _chapter = new(ChapterId, 210038001, 10, 100, 50, 300, 0, 0, 0, 0) { CanMultiplay = true, MultiPlayerCount = 3 };

    private string _roomId = RoomId;

    public QuestMultiStartSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);
        _gameDatabaseProviderMock.SetUpCoopRooms(() => _rooms);

        var masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        masterDataProviderMock.Setup(a => a.GetQuestChapter(It.IsAny<long>())).Returns(() => _chapter);
        masterDataProviderMock.Setup(a => a.QuestCampaignsOf(It.IsAny<long>(), It.IsAny<long>())).Returns([]);
        masterDataProviderMock.Setup(a => a.MaxStaminaOf(It.IsAny<int>(), It.IsAny<bool>())).Returns(20);
        masterDataProviderMock.Setup(a => a.DefineValueOf(It.IsAny<string>())).Returns(300);
        masterDataProviderMock.Setup(a => a.QuestDropsOf(It.IsAny<long>())).Returns([]);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest multi start should start the room's quest like a solo quest and send back the enemies")]
    public async Task Test1()
    {
        When("I start the room's quest");
        var response = await StartAsync();

        Then("I expect the chapter, my stamina less the chapter's cost, and the enemy");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestStartResponseViewModel>();
        body.Code.Should().Be(0);
        body.QuestChapter.MasterQuestChapterId.Should().Be(ChapterId);
        body.UserStatus.Stamina.Quantity.Should().Be(10);
        body.Enemies.Select(enemy => enemy.GetRawText()).Should().Equal(
            """{"enemyId":5,"masterEnemyId":700205073001,"masterQuestDropGroupId":0,"masterQuestDropIds":[]}""");
    }

    [Fact(DisplayName = "Quest multi start should save a battle tied to the room, with the multi party and nothing to resume")]
    public async Task Test2()
    {
        When("I start the room's quest");
        await StartAsync();

        Then("I expect the battle saved with the room id, my selected multi party, and no roster");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.QuestBattle!.MasterQuestChapterId == ChapterId
                && player.QuestBattle.CoopRoomId == RoomId
                && player.QuestBattle.PartyId == 2
                && player.QuestBattle.Roster.Count == 0
                && player.QuestBattle.Helpers.Count == 0)),
            Times.Once());
    }

    [Theory(DisplayName = "Quest multi start should refuse as gone a room id that is ")]
    [InlineData("unknown", "room-2")]
    [InlineData("blank", "")]
    public async Task Test3(string _, string roomId)
    {
        Given("I send a room id no room has");
        _roomId = roomId;

        When("I start the quest");
        var response = await StartAsync();

        Then("I expect the game's room gone code and no battle saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomGone", "This co-op room no longer exists.", $"No co-op room has the id {roomId}.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Quest multi start should refuse a player the host removed")]
    public async Task Test4()
    {
        Given("the host removed me");
        _rooms[0] = Room(host: 2) with { Kicked = [Defaults.AccountNumber] };

        When("I start the quest");
        var response = await StartAsync();

        Then("I expect the game's kicked code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomKicked", "The host removed this player from the co-op room.", $"The host removed player 1 from co-op room {RoomNumber}.");
    }

    [Fact(DisplayName = "Quest multi start should refuse a chapter that is not the room's")]
    public async Task Test5()
    {
        Given("the room is for another chapter");
        _rooms[0] = Room(host: 2) with { MasterQuestChapterId = ChapterId + 1 };

        When("I start the quest");
        var response = await StartAsync();

        Then("I expect the game's room gone code");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopRoomGone", "This co-op room no longer exists.", $"Co-op room {RoomNumber} is for chapter {ChapterId + 1}, not {ChapterId}.");
    }

    [Fact(DisplayName = "Quest multi start should refuse a chapter that can't be played in co-op")]
    public async Task Test6()
    {
        Given("the chapter is solo only");
        _chapter = _chapter with { CanMultiplay = false };

        When("I start the quest");
        var response = await StartAsync();

        Then("I expect the game's can not open code and no battle saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CoopUnavailable", "Co-op is off on this server, or this quest can't be played in co-op.", $"Chapter {ChapterId} can't be played in co-op.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    #region Helpers

    private Task<HttpResponseMessage> StartAsync() => _httpClient.PostGameAsync(
        "/api/quest/multi/start",
        Request(
            ("masterQuestChapterId", ChapterId),
            ("boostItemIds", new JsonArray()),
            ("enemies", new JsonArray(JsonNode.Parse("""{"enemyId":5,"masterEnemyId":700205073001,"masterQuestDropGroupId":0}"""))),
            ("questMultiRoomId", _roomId),
            ("isRetry", false)),
        Defaults.PlayerId);

    #endregion
}
