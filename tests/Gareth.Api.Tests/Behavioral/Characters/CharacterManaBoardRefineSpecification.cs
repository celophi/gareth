using Gareth.Api.Tests.TestModels.Characters;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Characters;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterManaBoardRefineSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AvatarMasterCharacterId = 600211101001;
    private const long CopperId = 1046001;
    private const long SilverId = 1046002;
    private const long FirstHpPanel = 101;
    private const long SecondHpPanel = 102;
    private const long HighLevelMpPanel = 201;
    private const long HighRarityLuckPanel = 301;
    private const int CopperGemPrice = 5;
    private const int SilverGemPrice = 10;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Items = [new() { MasterId = CopperId, Quantity = 20 }, new() { MasterId = SilverId, Quantity = 2 }],
        Equipments = [new() { EquipmentId = "e00000001", CharacterId = StarterRoster.AvatarCharacterId }],
    };

    private readonly TestCharacterManaBoardRefineRequestViewModel _request = new()
    {
        CharacterId = StarterRoster.AvatarCharacterId,
        MasterManaBoardPanelIds = [FirstHpPanel],
        UseGem = false,
        Hdr = Defaults.Hdr,
    };

    public CharacterManaBoardRefineSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.ManaBoardPanelsOf(It.IsAny<long>()))
            .Returns((long masterCharacterId) => masterCharacterId == AvatarMasterCharacterId
                ?
                [
                    new(FirstHpPanel, 1, 0, 1, 0, [new(CopperId, 4)]),
                    new(SecondHpPanel, 1, StarterRoster.StarterLevel, 1, 1, [new(CopperId, 9), new(SilverId, 2)]),
                    new(HighLevelMpPanel, 1, StarterRoster.StarterLevel + 1, 2, 0, [new(CopperId, 4)]),
                    new(HighRarityLuckPanel, StarterRoster.AvatarRarity + 1, 0, 7, 0, [new(CopperId, 4)]),
                ]
                : []);
        _masterDataProviderMock
            .Setup(a => a.ManaBoardItemGemPriceOf(It.IsAny<long>()))
            .Returns((long masterItemId) => masterItemId == CopperId ? CopperGemPrice : SilverGemPrice);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Character mana board refine should unlock the panel, take its materials, and return the character and the new totals")]
    public async Task Test1()
    {
        When("I unlock the first panel of the avatar");
        var response = await UnlockAsync();

        Then("I expect the avatar with the panel and its gear, and 16 of 20 materials left");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestCharacterManaBoardRefineResponseViewModel>();
        body.Character.CharacterId.Should().Be(StarterRoster.AvatarCharacterId);
        body.Character.MasterManaBoardPanelIds.Should().Equal(FirstHpPanel);
        body.Character.EquipmentIds.Should().Equal("e00000001");
        body.Items.Should().Equal(new TestItemViewModel { MasterItemId = 1046001, Quantity = 16 });
        body.Gem.Should().BeNull();

        Then("I expect the player to have been saved once, with both");
        var expected = _player with
        {
            Items = [new() { MasterId = CopperId, Quantity = 16 }, new() { MasterId = SilverId, Quantity = 2 }],
            ManaBoards = [new() { CharacterId = StarterRoster.AvatarCharacterId, UnlockedPanelIds = [FirstHpPanel] }],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected, options => options.Including(player => player.Items).Including(player => player.ManaBoards))),
            Times.Once());
    }

    [Fact(DisplayName = "Character mana board refine should unlock a whole chain and take the sum of the materials when Unlock All is pressed")]
    public async Task Test2()
    {
        Given("a request for two panels of the same stat, the later one first");
        _request.MasterManaBoardPanelIds = [SecondHpPanel, FirstHpPanel];

        When("I unlock them");
        var response = await UnlockAsync();

        Then("I expect both panels, and 4 + 9 copper and 2 silver to be gone");
        var body = await response.ReadGameContentAsAsync<TestCharacterManaBoardRefineResponseViewModel>();
        body.Character.MasterManaBoardPanelIds.Should().BeEquivalentTo([FirstHpPanel, SecondHpPanel]);
        body.Items.Should().Equal(
            new TestItemViewModel { MasterItemId = 1046001, Quantity = 7 },
            new TestItemViewModel { MasterItemId = 1046002, Quantity = 0 });
    }

    [Fact(DisplayName = "Character mana board refine should take nothing and return the same totals when the panel is already unlocked, as after a Retry")]
    public async Task Test3()
    {
        Given("the avatar already has the panel");
        _player = _player with
        {
            ManaBoards = [new() { CharacterId = StarterRoster.AvatarCharacterId, UnlockedPanelIds = [FirstHpPanel] }],
        };

        When("I unlock it again");
        var response = await UnlockAsync();

        Then("I expect the panel and all 20 materials");
        var body = await response.ReadGameContentAsAsync<TestCharacterManaBoardRefineResponseViewModel>();
        body.Character.MasterManaBoardPanelIds.Should().Equal(FirstHpPanel);
        body.Items.Should().Equal(new TestItemViewModel { MasterItemId = 1046001, Quantity = 20 });
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Theory(DisplayName = "Character mana board refine should return bad request and save nothing when ")]
    [InlineData("the panel before it is still locked", "c00000001", SecondHpPanel, 20, false, "ManaBoardPanelUnavailable", "The character cannot unlock this panel yet. It needs a higher level or rarity, or the panel before it.")]
    [InlineData("the character's level is too low", "c00000001", HighLevelMpPanel, 20, false, "ManaBoardPanelUnavailable", "The character cannot unlock this panel yet. It needs a higher level or rarity, or the panel before it.")]
    [InlineData("the character's rarity is too low", "c00000001", HighRarityLuckPanel, 20, false, "ManaBoardPanelUnavailable", "The character cannot unlock this panel yet. It needs a higher level or rarity, or the panel before it.")]
    [InlineData("the panel is not on the character's board", "c00000002", FirstHpPanel, 20, false, "ManaBoardPanelInvalid", "This panel is not on the character's mana board.")]
    [InlineData("the player has too few materials", "c00000001", FirstHpPanel, 3, false, "ItemsInsufficient", "The player does not have enough of these items.")]
    [InlineData("the player does not have the character", "c00000009", FirstHpPanel, 20, false, "CharacterNotFound", "The player does not have this character.")]
    public async Task Test4(
        string _, string characterId, long panelId, int owned, bool useGem, string expectedError, string expectedDetail)
    {
        Given("the request");
        _player = _player with { Items = [new() { MasterId = CopperId, Quantity = owned }, new() { MasterId = SilverId, Quantity = 2 }] };
        _request.CharacterId = characterId;
        _request.MasterManaBoardPanelIds = [panelId];
        _request.UseGem = useGem;

        When("I send it");
        var response = await UnlockAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(expectedError, expectedDetail);

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character mana board refine should return bad request when the request names a character but no panels")]
    public async Task Test5()
    {
        Given("a request without panels or a gem choice");
        _request.MasterManaBoardPanelIds = null;
        _request.UseGem = null;

        When("I send it");
        var response = await UnlockAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "ManaBoardPanelInvalid", "This panel is not on the character's mana board.");
    }

    [Fact(DisplayName = "Character mana board refine should return bad request when the request names no character")]
    public async Task Test6()
    {
        Given("a request without a character");
        _request.CharacterId = null;

        When("I send it");
        var response = await UnlockAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CharacterNotFound", "The player does not have this character.");
    }

    [Fact(DisplayName = "Character mana board refine should use the materials the player has and charge gems for the rest at each material's gem value, when gems should pay")]
    public async Task Test7()
    {
        Given("a player with 3 of the 4 copper the panel needs and 100 gems, who chose to pay with gems");
        _player = _player with { Items = [new() { MasterId = CopperId, Quantity = 3 }], Gems = 100 };
        _request.UseGem = true;

        When("I unlock the panel");
        var response = await UnlockAsync();

        Then("I expect the panel, no copper left, and 95 gems as the new balance");
        var body = await response.ReadGameContentAsAsync<TestCharacterManaBoardRefineResponseViewModel>();
        body.Character.MasterManaBoardPanelIds.Should().Equal(FirstHpPanel);
        body.Items.Should().Equal(new TestItemViewModel { MasterItemId = 1046001, Quantity = 0 });
        body.Gem.Should().Be(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 95 });

        Then("I expect the player saved with 95 gems");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Gems == 100 - CopperGemPrice)),
            Times.Once());
    }

    [Fact(DisplayName = "Character mana board refine should charge gems for every missing material of an Unlock All")]
    public async Task Test8()
    {
        Given("two panels needing 13 copper and 2 silver, a player with 3 copper and 100 gems, who chose to pay with gems");
        _player = _player with { Items = [new() { MasterId = CopperId, Quantity = 3 }], Gems = 100 };
        _request.MasterManaBoardPanelIds = [FirstHpPanel, SecondHpPanel];
        _request.UseGem = true;

        When("I unlock them");
        var response = await UnlockAsync();

        Then("I expect 10 copper at 5 and 2 silver at 10 charged, so 30 gems left");
        var body = await response.ReadGameContentAsAsync<TestCharacterManaBoardRefineResponseViewModel>();
        body.Gem.Should().Be(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 30 });
    }

    [Fact(DisplayName = "Character mana board refine should return bad request and save nothing when gems should pay for a missing material, but the player has too few")]
    public async Task Test9()
    {
        Given("a player with 3 of the 4 copper the panel needs and 4 gems, who chose to pay with gems");
        _player = _player with { Items = [new() { MasterId = CopperId, Quantity = 3 }], Gems = CopperGemPrice - 1 };
        _request.UseGem = true;

        When("I unlock the panel");
        var response = await UnlockAsync();

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "GemsInsufficient",
            "The player does not have enough gems.",
            "Making up the materials for character c00000001's panels costs 5 gems; the player has 4.");

        Then("I expect nothing to have been saved");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character mana board refine should send the progress of the mana board missions, one for each panel")]
    public async Task Test10()
    {
        Given("a mission for unlocking mana board panels");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.RefineManaBoard);

        When("I send the request");
        var response = await UnlockAsync();

        Then("I expect the mission's new progress in the reply");
        var reply = await response.ReadGameContentAsAsync<TestCharacterManaBoardRefineResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(1);
    }

    [Theory(DisplayName = "Character mana board refine should move a mission for one ally's panels that is one short of its goal to ")]
    [InlineData("cleared, when it names this ally", "600211101001", 100, MissionStatus.Clear)]
    [InlineData("nothing new, when it names another ally", "600210201002", 99, MissionStatus.Progress)]
    public async Task Test11(string _, string masterCharacterId, int expectedCount, MissionStatus expectedStatus)
    {
        Given("a mission for an ally's panels at 99 of 100");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.RefineManaBoardCharacter, masterCharacterId);
        _player = _player with
        {
            Missions = [TestMissionMasterData.Record(TestMissionMasterData.CountedMissionId, 99, MissionStatus.Progress)],
        };
        PlayerDataModel? saved = null;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, player => saved = player);

        When("I unlock a panel of the avatar");
        await UnlockAsync();

        Then("I expect the mission saved at that count and status");
        saved!.Missions.Should().Contain(TestMissionMasterData.Record(TestMissionMasterData.CountedMissionId, expectedCount, expectedStatus));
    }

    #region Helpers

    private Task<HttpResponseMessage> UnlockAsync() =>
        _httpClient.PostGameAsync("/api/character/manaboard/refine", _request, Defaults.PlayerId);

    #endregion
}
