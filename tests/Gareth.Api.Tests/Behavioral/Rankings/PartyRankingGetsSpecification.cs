using Gareth.Api.Tests.TestModels.Rankings;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public class PartyRankingGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EventId = 320000001001;
    private const long EpisodeId = 200000032001;
    private const long OtherEpisodeId = 200000031003;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        Name = "Rina",
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly List<PlayerDataModel> _others = [];

    private readonly TestRankingRequestViewModel _request = new()
    {
        MasterEventId = EventId,
        MasterQuestEpisodeId = EpisodeId,
        Hdr = Defaults.Hdr,
    };

    public PartyRankingGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);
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

    [Fact(DisplayName = "Party ranking gets should send the episode's seven parties, three slots each, the first selected")]
    public async Task Test1()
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

    [Fact(DisplayName = "Party ranking gets should refuse an episode that has no ranked event")]
    public async Task Test2()
    {
        Given("an episode outside any ranked event");
        _request.MasterQuestEpisodeId = OtherEpisodeId;

        When("I get its ranking parties");
        var response = await PostAsync("/api/party/ranking/gets");

        Then("I expect no such parties");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PartyNotFound", "This party does not exist.", $"Episode {OtherEpisodeId} has no ranking parties.");
    }

    [Fact(DisplayName = "Party ranking gets should send each character's power worked out from the game's stats")]
    public async Task Test3()
    {
        Given("the avatar has 1,800 HP in the game data");
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.AvatarMasterCharacterId, 1800);

        When("I get the ranking parties");
        var response = await PostAsync("/api/party/ranking/gets");

        Then("I expect the avatar and the first party to show 1,800 power");
        var party = (await response.ReadGameJsonAsync()).GetProperty("rankingParties")[0];
        party.GetProperty("slots")[0].GetProperty("mainScore").GetInt64().Should().Be(1800);
        party.GetProperty("score").GetInt64().Should().Be(1800);
    }

    #region Helpers

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
