using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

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
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly QuestChapterMasterInfo _questChapter = new(ChapterId, EpisodeId, 10, 100, 50, 300, 0, 0);

    private readonly TestQuestStartRequestViewModel _request = new()
    {
        MasterQuestChapterId = ChapterId,
        Enemies = [],
        IsRetry = false,
        Hdr = Defaults.Hdr,
    };

    public QuestStartSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(() => _questChapter);
        _masterDataProviderMock
            .Setup(a => a.QuestDropsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == CandyDropGroupId
                ? [new QuestDropMasterInfo(CandyDropId, CandyDropGroupId, 1, 10000, CandyDropRewardGroupId)]
                : []);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId == CandyDropRewardGroupId
                ? [new QuestRewardMasterInfo(7103, CandyDropRewardGroupId, QuestRewardMasterInfo.ItemRewardType, 1010001, 1)]
                : []);

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(0);

        _responseSigningProviderMock = webApplicationFactory.Mock<IResponseSigningProvider>();
        _responseSigningProviderMock
            .Setup(a => a.Sign(It.IsAny<byte[]>()))
            .Returns(() => Defaults.Signature);

        _timeProviderMock = webApplicationFactory.Mock<TimeProvider>();
        _timeProviderMock
            .Setup(a => a.GetUtcNow())
            .Returns(() => Defaults.UtcNow);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest start should return an unplayed chapter and the player's status when the chapter was never played")]
    public async Task Test1()
    {
        When("I start the quest");
        var response = await StartQuestAsync();

        Then("I expect a chapter with no plays that never expires, and full stamina");
        var body = await response.ReadGameContentAsAsync<QuestStartResponse>();
        response.ShouldBeOk();
        body.Should().BeEquivalentTo(new QuestStartResponse(
            0,
            new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 0, 0, 0, 0),
            ExpectedViewModels.StarterUserStatus(),
            [],
            [],
            []));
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
        var body = await response.ReadGameContentAsAsync<QuestStartResponse>();
        body.QuestChapter.Should().BeEquivalentTo(
            new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 3, 2, 4200, 0));
    }

    [Fact(DisplayName = "Quest start should look up the chapter's episode in the master data")]
    public async Task Test3()
    {
        When("I start the quest");
        await StartQuestAsync();

        Then("I expect the master data to have been asked for the requested chapter");
        _masterDataProviderMock.Verify(a => a.GetQuestChapter(ChapterId), Times.Once());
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
        var body = await response.ReadGameContentAsAsync<QuestStartResponse>();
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
        var body = await response.ReadGameContentAsAsync<QuestStartResponse>();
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
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("enemies").GetArrayLength().Should().Be(0);
        body.ShouldContainNoNulls();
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
        var body = await response.ReadGameContentAsAsync<QuestStartResponse>();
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

    #region Helpers

    private Task<HttpResponseMessage> StartQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/start", _request, Defaults.PlayerId);

    private sealed record QuestStartResponse(
        int Code,
        QuestChapterStructViewModel QuestChapter,
        Gareth.Api.Users.UserStatusViewModel UserStatus,
        IReadOnlyList<JsonElement> Tickets,
        IReadOnlyList<JsonElement> Items,
        IReadOnlyList<JsonElement> Enemies);

    #endregion
}
