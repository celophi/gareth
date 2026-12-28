using Gareth.Api.Tests.TestModels.Parties;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Parties;

public class PartyGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private readonly TestUserGetsRequestViewModel _request = new()
    {
        Hdr = Defaults.Hdr,
    };

    public PartyGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Party gets should return starter parties one to seven when the player has stored none")]
    public async Task Test1()
    {
        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the avatar in every party and the companion in party one");
        await response.ShouldBeOkWithGameResponseAsync(
            new TestPartyGetsResponseViewModel { Code = 0, Parties = ExpectedViewModels.StarterParties() });
    }

    [Fact(DisplayName = "Party gets should return the starter parties when the player's stored party list is empty")]
    public async Task Test2()
    {
        Given("the player has an empty party list");
        _player = _player! with { Parties = [] };

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the starter parties");
        await response.ShouldBeOkWithGameResponseAsync(
            new TestPartyGetsResponseViewModel { Code = 0, Parties = ExpectedViewModels.StarterParties() });
    }

    [Fact(DisplayName = "Party gets should return the player's stored parties with their items, titles and scores")]
    public async Task Test3()
    {
        Given("the player has stored one party");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel
                {
                    PartyId = 3,
                    Slots = [new PartySlotDataModel { MainCharacterId = "c00000002", SubCharacterId = "c00000001", MainScore = 10, SubScore = 5 }],
                    MasterItemIds = [41, 42],
                    MasterUserTitleId = 7,
                    MasterUserTitleIdForEfficacy = 8,
                    Score = 15,
                },
            ],
        };

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the stored party only");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartyGetsResponseViewModel
        {
            Code = 0,
            Parties =
            [
                new TestPartyViewModel
                {
                    PartyId = 3,
                    Slots = [new TestPartySlotViewModel { MainCharacterId = "c00000002", SubCharacterId = "c00000001", MainScore = 10, SubScore = 5 }],
                    MasterItemIds = [41, 42],
                    MasterUserTitleId = 7,
                    MasterUserTitleIdForEfficacy = 8,
                    Score = 15,
                },
            ],
        });
    }

    [Fact(DisplayName = "Party gets should calculate power from character stats when master status data is available")]
    public async Task Test5()
    {
        Given("a starter avatar whose stored score is stale, with 1,000 HP in the game data, and each HP counted as one power");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel
                {
                    PartyId = 1,
                    Slots = [new PartySlotDataModel { MainCharacterId = "c00000001", MainScore = 7 }],
                    Score = 7,
                },
            ],
        };
        _masterDataProviderMock.Setup(master => master.GetCharacter(600211101001)).Returns(
            new CharacterMasterInfo(600211101001, 1, 3201000032) { MasterCharacterStatusId = 2 });
        var stats = new CombatStats(1000, 100, 500, 500, 500, 500, 100);
        _masterDataProviderMock.Setup(master => master.FindCharacterStatus(2)).Returns(
            new CharacterStatusMasterInfo(2, stats, stats, stats));
        _masterDataProviderMock.Setup(master => master.WeaponTypeOf(3201000032)).Returns(8);
        _masterDataProviderMock.Setup(master => master.DefineValueOf(Defines.PartyHpCoefficient)).Returns(10_000);

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("the slot and party contain the calculated power");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartyGetsResponseViewModel
        {
            Code = 0,
            Parties =
            [
                new TestPartyViewModel
                {
                    PartyId = 1,
                    Slots =
                    [
                        new TestPartySlotViewModel { MainCharacterId = "c00000001", SubCharacterId = string.Empty, MainScore = 1000, SubScore = 0 },
                    ],
                    MasterItemIds = [],
                    MasterUserTitleId = 0,
                    MasterUserTitleIdForEfficacy = 0,
                    Score = 1000,
                },
            ],
        });
    }

    [Fact(DisplayName = "Party gets should return bad request when no player has the user id")]
    public async Task Test4()
    {
        Given("no player has the user id");
        _player = default;

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Party gets should add the power of the gear and memory gem each character wears")]
    public async Task Test6()
    {
        Given("an avatar with 1,000 HP wearing a gem of 200 HP and a ring of ten percent HP, a companion with 500 HP, and a spare gem and ring");
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.AvatarMasterCharacterId, 1000);
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.CompanionMasterCharacterId, 500);
        _masterDataProviderMock.SetUpWornPower(gemHp: 200, ringRatio: 11_000);
        _player = _player! with
        {
            Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000001", SubCharacterId = "c00000002" }] }],
            MemoryGems = [TestPowerMasterData.GemOf("c00000001"), TestPowerMasterData.GemOf(string.Empty)],
            Equipments = [TestPowerMasterData.RingOf("c00000001"), TestPowerMasterData.RingOf(string.Empty)],
        };

        When("I get the parties");
        var response = await GetPartiesAsync();

        Then("I expect 1,320 power for the avatar, 500 for the companion, and 1,820 for the party");
        await response.ShouldBeOkWithGameResponseAsync(new TestPartyGetsResponseViewModel
        {
            Code = 0,
            Parties =
            [
                new TestPartyViewModel
                {
                    PartyId = 1,
                    Slots =
                    [
                        new TestPartySlotViewModel { MainCharacterId = "c00000001", SubCharacterId = "c00000002", MainScore = 1320, SubScore = 500 },
                    ],
                    MasterItemIds = [],
                    MasterUserTitleId = 0,
                    MasterUserTitleIdForEfficacy = 0,
                    Score = 1820,
                },
            ],
        });
    }

    #region Helpers

    private Task<HttpResponseMessage> GetPartiesAsync() =>
        _httpClient.PostGameAsync("/api/party/gets", _request, Defaults.PlayerId);

    #endregion
}
