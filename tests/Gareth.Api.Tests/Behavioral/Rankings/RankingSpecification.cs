using System.Text.Json;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public class RankingSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EventId = 320000001001;
    private const long EpisodeId = 200000032001;
    private const long ChapterId = 210032001101;
    private const long OtherEpisodeId = 200000031003;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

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
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.ListPlayersAsync())
            .ReturnsAsync(() => [_player, .. _others]);

        var rankingEvent = new EventMasterInfo(EventId, EpisodeId, EventMasterInfo.RankingType, false, ReleaseWindow.Always, ReleaseWindow.Never);
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.Setup(a => a.Events()).Returns([rankingEvent]);
        _masterDataProviderMock.Setup(a => a.FindEvent(EventId)).Returns(rankingEvent);
        _masterDataProviderMock.Setup(a => a.EventOfEpisode(EpisodeId)).Returns(rankingEvent);
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 5, 0));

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

    [Fact(DisplayName = "Event report should keep the reported player and send the report record")]
    public async Task Test3()
    {
        Given("a player who reports player 1000002");
        _request.TargetUserId = 1000002;

        When("I report them");
        var response = await PostAsync("/api/quest/event/report");

        Then("I expect the report sent back and saved");
        (await response.ReadGameJsonAsync()).GetProperty("eventReport").GetRawText().Should().Be(
            $$"""{"masterEventId":{{EventId}},"reportUserIds":[1000002],"lastReportedAt":{{Defaults.UtcNowUnixSeconds}}}""");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Rankings.Single().ReportedUserIds.Single() == 1000002)),
            Times.Once());
    }

    [Fact(DisplayName = "Event report should refuse a second report of the same player")]
    public async Task Test4()
    {
        Given("a player who already reported player 1000002");
        _player = _player with { Rankings = [new RankingDataModel { MasterEventId = EventId, ReportedUserIds = [1000002] }] };
        _request.TargetUserId = 1000002;

        When("I report them again");
        var response = await PostAsync("/api/quest/event/report");

        Then("I expect the report refused");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "RankingReportRepeated", "This player was already reported in this event.", $"Player 1000002 was already reported in event {EventId}.");
    }

    [Fact(DisplayName = "Ranking party gets should send the episode's seven parties, three slots each, the first selected")]
    public async Task Test5()
    {
        When("I get the ranking parties");
        var response = await PostAsync("/api/party/ranking/gets");

        Then("I expect seven parties with three slots, the avatar leading the first");
        var parties = (await response.ReadGameJsonAsync()).GetProperty("rankingParties").EnumerateArray().ToList();
        parties.Should().HaveCount(7);
        parties.Should().OnlyContain(party => party.GetProperty("slots").GetArrayLength() == 3);
        parties.Select(party => party.GetProperty("isSelected").GetBoolean()).Should().Equal(true, false, false, false, false, false, false);
        parties[0].GetProperty("slots")[0].GetProperty("mainCharacterId").GetString().Should().Be("c00000001");
    }

    [Fact(DisplayName = "Ranking party gets should refuse an episode that has no ranked event")]
    public async Task Test6()
    {
        Given("an episode outside any ranked event");
        _request.MasterQuestEpisodeId = OtherEpisodeId;

        When("I get its ranking parties");
        var response = await PostAsync("/api/party/ranking/gets");

        Then("I expect no such parties");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PartyNotFound", "This party does not exist.", $"Episode {OtherEpisodeId} has no ranking parties.");
    }

    [Fact(DisplayName = "Ranking party sets should save the party, select it, and drop subs for a half-party event")]
    public async Task Test7()
    {
        Given("party 2 with a sub, selected");
        _request.RankingParties =
        [
            new TestRankingPartyRequestViewModel
            {
                MasterQuestEpisodeId = EpisodeId,
                PartyId = 2,
                Slots = [new TestPartySlotRequestViewModel { MainCharacterId = "c00000001", SubCharacterId = "c00000002" }, null],
                IsSelected = true,
            },
            null,
        ];

        When("I save it");
        var response = await PostAsync("/api/party/ranking/sets");

        Then("I expect party 2 selected, with its sub dropped, and saved");
        var parties = (await response.ReadGameJsonAsync()).GetProperty("rankingParties").EnumerateArray().ToList();
        parties.Single(party => party.GetProperty("isSelected").GetBoolean()).GetProperty("partyId").GetInt32().Should().Be(2);
        parties[1].GetProperty("slots")[0].GetProperty("subCharacterId").GetString().Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.RankingParties.Single(party => party.IsSelected).PartyId == 2)),
            Times.Once());
    }

    [Fact(DisplayName = "Ranking party recommend should fill the party with the player's characters")]
    public async Task Test8()
    {
        Given("party 1");
        _request.PartyId = 1;

        When("I ask for a recommended party");
        var response = await PostAsync("/api/party/ranking/recommend");

        Then("I expect party 1 of the episode, with three mains and no subs, since the event is a half party");
        var party = (await response.ReadGameJsonAsync()).GetProperty("rankingParty");
        party.GetProperty("masterQuestEpisodeId").GetInt64().Should().Be(EpisodeId);
        party.GetProperty("partyId").GetInt32().Should().Be(1);
        party.GetProperty("slots").EnumerateArray().Select(slot => slot.GetProperty("subCharacterId").GetString()).Should().Equal("", "", "");
        party.GetProperty("slots")[0].GetProperty("mainCharacterId").GetString().Should().NotBeEmpty();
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
