using Gareth.Api.Parties;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyRecommendSpecification : IClassFixture<WebApplicationFactoryFixture>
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

    public PartyRecommendSpecification(WebApplicationFactoryFixture webApplicationFactory)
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

    [Fact(DisplayName = "Party recommend should fill the party with the six strongest playable characters, one of each identity, when any attribute is asked for")]
    public async Task Test1()
    {
        When("I ask for a recommended party two of any attribute");
        var response = await RecommendAsync();

        Then("I expect the three strongest as mains and the next three as subs");
        var body = await response.ReadGameContentAsAsync<PartyRecommendResponseViewModel>();
        body.Party.Should().BeEquivalentTo(new PartyStructViewModel(
            2,
            [
                new PartySlotStructViewModel("c00000004", "c00000002", 0, 0),
                new PartySlotStructViewModel("c00000003", "c00000000", 0, 0),
                new PartySlotStructViewModel("c00000005", "c00000001", 0, 0),
            ],
            [],
            0,
            0,
            0));
        body.Characters.Select(character => character.CharacterId).Should().Equal("c00000004", "c00000003", "c00000005", "c00000002", "c00000000", "c00000001");
        body.MemoryGems.Should().BeEmpty();
    }

    [Fact(DisplayName = "Party recommend should only pick characters of the asked attribute and leave the other slots empty")]
    public async Task Test2()
    {
        Given("the client asks for fire");
        _request.AttributeType = 4;

        When("I ask for a recommended party two");
        var response = await RecommendAsync();

        Then("I expect the two fire characters as the first two mains");
        var body = await response.ReadGameContentAsAsync<PartyRecommendResponseViewModel>();
        body.Party.Slots.Should().Equal(
            new PartySlotStructViewModel("c00000003", string.Empty, 0, 0),
            new PartySlotStructViewModel("c00000005", string.Empty, 0, 0),
            new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0));
    }

    [Fact(DisplayName = "Party recommend should save the recommended party")]
    public async Task Test3()
    {
        When("I ask for a recommended party two");
        await RecommendAsync();

        Then("I expect the player to have been saved with the recommended party two");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Parties!.Count == 7
                && player.Parties[1].Slots[0].MainCharacterId == "c00000004"
                && player.Parties[0].Slots[0].MainCharacterId == "c00000001")),
            Times.Once());
    }

    [Fact(DisplayName = "Party recommend should recommend party one with any attribute when the client leaves both out")]
    public async Task Test4()
    {
        Given("the client sends no party id and no attribute");
        _request.PartyId = null;
        _request.AttributeType = null;

        When("I ask for a recommended party");
        var response = await RecommendAsync();

        Then("I expect party one led by the strongest character");
        var body = await response.ReadGameContentAsAsync<PartyRecommendResponseViewModel>();
        body.Party.PartyId.Should().Be(1);
        body.Party.Slots[0].MainCharacterId.Should().Be("c00000004");
    }

    [Fact(DisplayName = "Party recommend should return bad request when the party does not exist")]
    public async Task Test5()
    {
        Given("the client asks for party nine");
        _request.PartyId = 9;

        When("I ask for a recommended party");
        var response = await RecommendAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("PartyNotFound", "This party does not exist.", "Party 9 doesn't exist.");
    }

    [Fact(DisplayName = "Party multi recommend should fill the co-op party with the three strongest playable characters")]
    public async Task Test6()
    {
        When("I ask for a recommended co-op party two");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect the three strongest characters");
        await response.ShouldBeOkWithGameResponseAsync(new PartyMultiRecommendResponseViewModel(
            0,
            new MultiPartyStructViewModel(
                2,
                [
                    new MultiPartySlotStructViewModel("c00000004", 0),
                    new MultiPartySlotStructViewModel("c00000003", 0),
                    new MultiPartySlotStructViewModel("c00000005", 0),
                ],
                [],
                0,
                0,
                0)));
    }

    [Fact(DisplayName = "Party multi recommend should save the recommended co-op party")]
    public async Task Test7()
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
    public async Task Test8()
    {
        Given("the client asks for co-op party six");
        _request.PartyId = 6;

        When("I ask for a recommended co-op party");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("PartyNotFound", "This party does not exist.", "Co-op party 6 doesn't exist.");
    }

    [Fact(DisplayName = "Party multi recommend should recommend co-op party one with any attribute when the client leaves both out")]
    public async Task Test9()
    {
        Given("the client sends no party id and no attribute");
        _request.PartyId = null;
        _request.AttributeType = null;

        When("I ask for a recommended co-op party");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect co-op party one led by the strongest character");
        var body = await response.ReadGameContentAsAsync<PartyMultiRecommendResponseViewModel>();
        body.MultiParty.PartyId.Should().Be(1);
        body.MultiParty.Slots[0].CharacterId.Should().Be("c00000004");
    }

    [Fact(DisplayName = "Party recommend should send each recommended character's power worked out from the game's stats")]
    public async Task Test10()
    {
        Given("the strongest character has 1,500 HP in the game data");
        _masters[600000000004] = _masters[600000000004] with { MasterCharacterStatusId = 9 };
        _masterDataProviderMock.SetUpStatus(9, 1500);

        When("I ask for a recommended party two of any attribute");
        var response = await RecommendAsync();

        Then("I expect it to show 1,500 power and the party to add up to the same");
        var body = await response.ReadGameContentAsAsync<PartyRecommendResponseViewModel>();
        body.Party.Slots[0].Should().Be(new PartySlotStructViewModel("c00000004", "c00000002", 1500, 0));
        body.Party.Score.Should().Be(1500);
    }

    [Fact(DisplayName = "Party multi recommend should send each recommended character's power worked out from the game's stats")]
    public async Task Test11()
    {
        Given("the strongest character has 1,500 HP in the game data");
        _masters[600000000004] = _masters[600000000004] with { MasterCharacterStatusId = 9 };
        _masterDataProviderMock.SetUpStatus(9, 1500);

        When("I ask for a recommended co-op party two");
        var response = await _httpClient.PostGameAsync("/api/party/multi/recommend", _request, Defaults.PlayerId);

        Then("I expect it to show 1,500 power and the party to add up to the same");
        var body = await response.ReadGameContentAsAsync<PartyMultiRecommendResponseViewModel>();
        body.MultiParty.Slots[0].Should().Be(new MultiPartySlotStructViewModel("c00000004", 1500));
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

    private Task<HttpResponseMessage> RecommendAsync() =>
        _httpClient.PostGameAsync("/api/party/recommend", _request, Defaults.PlayerId);

    #endregion
}
