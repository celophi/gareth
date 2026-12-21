using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public partial class RankingSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EventId = 320000001001;
    private const long EpisodeId = 200000032001;
    private const long ChapterId = 210032001101;
    private const long OtherEpisodeId = 200000031003;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Rina",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private List<PlayerDataModel> _others = [];

    private readonly TestRankingRequestViewModel _request = new()
    {
        MasterEventId = EventId,
        MasterQuestEpisodeId = EpisodeId,
        Hdr = Defaults.Hdr,
    };

    public RankingSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.ListRankedPlayersAsync(It.IsAny<long>()))
            .ReturnsAsync(() => [_player, .. _others]);

        var rankingEvent = new EventMasterInfo(EventId, EpisodeId, EventMasterInfo.RankingType, false, ReleaseWindow.Always, ReleaseWindow.Never);
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.Setup(a => a.Events()).Returns([rankingEvent]);
        _masterDataProviderMock.Setup(a => a.FindEvent(EventId)).Returns(rankingEvent);
        _masterDataProviderMock.Setup(a => a.EventOfEpisode(EpisodeId)).Returns(rankingEvent);
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 5, 0));



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Ranking list should send the board from the offset, best score first, with each entrant's profile and party")]
    public async Task Test1()
    {
        Given("two other players and the player, all with scores");
        _player = _player with { Rankings = [Record(20000, partyMasterId: 600210305001)] };
        _others = [Other(2, "Ann", 30000), Other(3, "Bo", 10000), new PlayerDataModel { Number = 4 }];

        When("I list the board");
        var response = await PostAsync("/api/quest/event/ranking/list");

        Then("I expect the three runs in score order, the player's name and party, and the player's empty report record");
        var json = await response.ReadGameJsonAsync();
        var scores = json.GetProperty("rankingScores").EnumerateArray().ToList();
        scores.Select(score => (score.GetProperty("rank").GetInt32(), score.GetProperty("userProfile").GetProperty("userId").GetInt64(), score.GetProperty("totalScore").GetInt32()))
            .Should().Equal((1, 1000002, 30000), (2, Defaults.UserId, 20000), (3, 1000003, 10000));
        scores[1].GetProperty("userProfile").GetProperty("name").GetString().Should().Be("Rina");
        scores[1].GetProperty("groupId").GetInt32().Should().Be(1);
        scores[1].GetProperty("party").GetProperty("slots")[0].GetProperty("mainCharacter").GetProperty("masterCharacterId").GetInt64().Should().Be(600210305001);
        json.GetProperty("eventReport").GetRawText().Should().Be($$"""{"masterEventId":{{EventId}},"reportUserIds":[],"lastReportedAt":0}""");
    }

    [Theory(DisplayName = "Ranking list should send only the player's own entry when asked for it, and nothing when")]
    [InlineData("the player has a score", true, 1)]
    [InlineData("the player has no score", false, 0)]
    public async Task Test2(string _, bool hasScore, int count)
    {
        Given("another player above, and the player with or without a score");
        _player = _player with { Rankings = hasScore ? [Record(20000)] : [] };
        _others = [Other(2, "Ann", 30000)];
        _request.SelfOnly = true;

        When("I list my own entry");
        var response = await PostAsync("/api/quest/event/ranking/list");

        Then("I expect only my entry, ranked against the others");
        var scores = (await response.ReadGameJsonAsync()).GetProperty("rankingScores");
        scores.GetArrayLength().Should().Be(count);
        if (hasScore)
        {
            scores[0].GetProperty("rank").GetInt32().Should().Be(2);
        }
    }

    #region Helpers

    private static RankingDataModel Record(int totalScore, long partyMasterId = 0) => new()
    {
        MasterEventId = EventId,
        Best = new RankingRunDataModel
        {
            MasterQuestEpisodeId = EpisodeId,
            MasterQuestChapterId = ChapterId,
            TotalScore = totalScore,
            Party = [new RankingSlotDataModel { MainCharacter = new RankingUnitDataModel { MasterId = partyMasterId, Rarity = 5, Level = 100 } }],
            AchievedAt = Defaults.RegisteredAtUnixSeconds,
        },
    };

    private static PlayerDataModel Other(long number, string name, int totalScore) => new()
    {
        Number = number,
        Name = name,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Rankings = [Record(totalScore)],
    };

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
