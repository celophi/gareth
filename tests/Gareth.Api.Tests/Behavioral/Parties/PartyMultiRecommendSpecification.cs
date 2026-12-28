using Gareth.Api.Tests.TestModels.Parties;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyMultiRecommendSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private readonly Dictionary<long, CharacterMasterInfo> _masters = new()
    {
        [600000000003] = new CharacterMasterInfo(600000000003, 5, 0) { Attribute = 4 },
        [600000000004] = new CharacterMasterInfo(600000000004, 5, 0, MasterIdentityId: 77) { Attribute = 1 },
        [600000000005] = new CharacterMasterInfo(600000000005, 4, 0) { Attribute = 4, CharacterType = CharacterMasterInfo.MainCharacterType },
        [600000000006] = new CharacterMasterInfo(600000000006, 5, 0, MasterIdentityId: 77) { Attribute = 1 },
        [600000000007] = new CharacterMasterInfo(600000000007, 6, 0) { Attribute = 4, CharacterType = CharacterMasterInfo.EvolveMaterialType },
    };

    private readonly TestPartyRecommendRequestViewModel _request = new()
    {
        PartyId = 2,
        AttributeType = 0,
        Hdr = Defaults.Hdr,
    };

    private readonly PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public PartyMultiRecommendSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long id) => _masters.GetValueOrDefault(id, new CharacterMasterInfo(id, 1, 0)));

        _player = _player! with
        {
            Characters =
            [
                Character("c00000003", 600000000003, 5, 80, 0),
                Character("c00000004", 600000000004, 5, 90, 0),
                Character("c00000005", 600000000005, 4, 100, 0),
                Character("c00000006", 600000000006, 5, 90, 0),
                Character("c00000007", 600000000007, 6, 100, 0),
            ],
        };

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Party multi recommend should fill the co-op party with the three strongest playable characters")]
    public async Task Test1()
    {
        When("I ask for a recommended co-op party two");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect the three strongest characters");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartyMultiRecommendResponseViewModel
        {
            Code = 0,
            MultiParty = new TestMultiPartyViewModel
            {
                PartyId = 2,
                Slots =
                [
                    new TestMultiPartySlotViewModel { CharacterId = "c00000004", Score = 0 },
                    new TestMultiPartySlotViewModel { CharacterId = "c00000003", Score = 0 },
                    new TestMultiPartySlotViewModel { CharacterId = "c00000005", Score = 0 },
                ],
                MasterItemIds = [],
                MasterUserTitleId = 0,
                MasterUserTitleIdForEfficacy = 0,
                Score = 0,
            },
        });
    }

    [Fact(DisplayName = "Party multi recommend should save the recommended co-op party")]
    public async Task Test2()
    {
        When("I ask for a recommended co-op party two");
        await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect the player to have been saved with the recommended co-op party two");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.MultiParties!.Count == 5 && player.MultiParties[1].Slots[2].CharacterId == "c00000005")),
            Times.Once());
    }

    [Fact(DisplayName = "Party multi recommend should return bad request when the co-op party does not exist")]
    public async Task Test3()
    {
        Given("the client asks for co-op party six");
        _request.PartyId = 6;

        When("I ask for a recommended co-op party");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("PartyNotFound", "This party does not exist.", "Co-op party 6 doesn't exist.");
    }

    [Fact(DisplayName = "Party multi recommend should recommend co-op party one with any attribute when the client leaves both out")]
    public async Task Test4()
    {
        Given("the client sends no party id and no attribute");
        _request.PartyId = null;
        _request.AttributeType = null;

        When("I ask for a recommended co-op party");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect co-op party one led by the strongest character");
        var body = await response.ReadGameContentAsAsync<TestPartyMultiRecommendResponseViewModel>();
        body.MultiParty.PartyId.Should().Be(1);
        body.MultiParty.Slots[0].CharacterId.Should().Be("c00000004");
    }

    [Fact(DisplayName = "Party multi recommend should send each recommended character's power worked out from the game's stats")]
    public async Task Test5()
    {
        Given("the strongest character has 1,500 HP in the game data");
        _masters[600000000004] = _masters[600000000004] with { MasterCharacterStatusId = 9 };
        _masterDataProviderMock.SetUpStatus(9, 1500);

        When("I ask for a recommended co-op party two");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect it to show 1,500 power and the party to add up to the same");
        var body = await response.ReadGameContentAsAsync<TestPartyMultiRecommendResponseViewModel>();
        body.MultiParty.Slots[0].Should().Be(new TestMultiPartySlotViewModel { CharacterId = "c00000004", Score = 1500 });
        body.MultiParty.Score.Should().Be(1500);
    }

    #region Helpers

    private static CharacterDataModel Character(string characterId, long masterCharacterId, int rarity, int level, int limitBreakCount) =>
        new()
        {
            CharacterId = characterId,
            MasterCharacterId = masterCharacterId,
            Rarity = rarity,
            Level = level,
            LimitBreakCount = limitBreakCount,
        };

    #endregion
}
