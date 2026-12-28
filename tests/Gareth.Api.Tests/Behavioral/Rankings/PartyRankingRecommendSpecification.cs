using Gareth.Api.Tests.TestModels.Rankings;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public class PartyRankingRecommendSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long EventId = 320000001001;
    private const long EpisodeId = 200000032001;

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

    public PartyRankingRecommendSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party ranking recommend should fill the party with the player's characters")]
    public async Task Test1()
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

    [Fact(DisplayName = "Party ranking recommend should send each character's power worked out from the game's stats")]
    public async Task Test2()
    {
        Given("party 1, and the avatar has 1,800 HP in the game data");
        _request.PartyId = 1;
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.AvatarMasterCharacterId, 1800);

        When("I ask for a recommended party");
        var response = await PostAsync("/api/party/ranking/recommend");

        Then("I expect the avatar to show 1,800 power and the party to add up to the same");
        var party = (await response.ReadGameJsonAsync()).GetProperty("rankingParty");
        party.GetProperty("slots").EnumerateArray()
            .Single(slot => slot.GetProperty("mainCharacterId").GetString() == "c00000001")
            .GetProperty("mainScore").GetInt64().Should().Be(1800);
        party.GetProperty("score").GetInt64().Should().Be(1800);
    }

    #region Helpers

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
