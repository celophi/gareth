using Gareth.Api.Tests.TestModels.Parties;
using Gareth.Api.Tests.TestModels.Rankings;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Rankings;

public class PartyRankingSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public PartyRankingSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party ranking sets should save the party, select it, and drop subs for a half-party event")]
    public async Task Test1()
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

    [Fact(DisplayName = "Party ranking sets should send each character's power worked out from the game's stats")]
    public async Task Test2()
    {
        Given("party 2 led by the avatar, which has 1,800 HP in the game data");
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.AvatarMasterCharacterId, 1800);
        _request.RankingParties =
        [
            new TestRankingPartyRequestViewModel
            {
                MasterQuestEpisodeId = EpisodeId,
                PartyId = 2,
                Slots = [new TestPartySlotRequestViewModel { MainCharacterId = "c00000001" }],
                IsSelected = true,
            },
        ];

        When("I save it");
        var response = await PostAsync("/api/party/ranking/sets");

        Then("I expect party 2 to show 1,800 power");
        var parties = (await response.ReadGameJsonAsync()).GetProperty("rankingParties").EnumerateArray().ToList();
        parties.Single(party => party.GetProperty("partyId").GetInt32() == 2).GetProperty("score").GetInt64().Should().Be(1800);
    }

    #region Helpers

    private Task<HttpResponseMessage> PostAsync(string path) => _httpClient.PostGameAsync(path, _request, Defaults.PlayerId);

    #endregion
}
