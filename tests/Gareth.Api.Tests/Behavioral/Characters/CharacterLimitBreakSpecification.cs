using System.Globalization;
using Gareth.Api.Tests.TestModels.Characters;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using static Gareth.Api.Tests.Common.TestCharacterGrowthMasterData;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterLimitBreakSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long SmallTomeId = 1020001;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Characters =
        [
            Character("c00000003", TargetMasterId, level: 50),
            Character("c00000004", TargetMasterId),
            Character("c00000005", AnyAttributeMaterialMasterId),
            Character("c00000006", OtherAttributeMaterialMasterId),
            Character("c00000007", OtherMasterId),
            Character("c00000008", TiedTargetMasterId),
            Character("c00000009", TiedMaterialMasterId),
        ],
        CharacterSequence = 9,
        Equipments = [new EquipmentDataModel { EquipmentId = "e00000001", MasterEquipmentId = 5001, CharacterId = "c00000004" }],
        MemoryGems = [new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 4001110001, CharacterId = "c00000004" }],
        Points = [Balance(LucreId, 20_000)],
        Items = [Balance(SmallTomeId, 10)],
    };

    private readonly TestCharacterGrowthRequestViewModel _request = new()
    {
        CharacterId = "c00000003",
        CharacterIds = ["c00000004", "c00000005"],
        Hdr = Defaults.Hdr,
    };

    public CharacterLimitBreakSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;
        _gameDatabaseProviderMock.MockPlayerStore(() => _player, saved => _player = saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.SetUpCharacterGrowth();
        _masterDataProviderMock
            .Setup(a => a.CharacterLevelExpOf(1))
            .Returns([.. Enumerable.Range(0, 100).Select(level => level * 10)]);
        _masterDataProviderMock
            .Setup(a => a.CharacterExpItemValueOf(SmallTomeId))
            .Returns(100);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Character limit break should use up the materials, raise the count and charge 5,000 lucre each")]
    public async Task Test1()
    {
        When("I limit break a star three water character with a copy of itself and an any-attribute star three material");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect it sent with two limit breaks and 10,000 lucre left");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestCharacterGrowthResponseViewModel>();
        body.Character.CharacterId.Should().Be("c00000003");
        body.Character.LimitBreakCount.Should().Be(2);
        body.Point.Should().Be(new TestPointViewModel { MasterPointId = LucreId, Quantity = 10000 });
        await response.ShouldContainNoNullsAsync();

        Then("I expect the materials gone, the count and lucre saved, and the copy's gear and gem taken off");
        _player.Characters.Select(character => character.CharacterId).Should().NotContain(["c00000004", "c00000005"]);
        _player.Characters.Single(character => character.CharacterId == "c00000003").LimitBreakCount.Should().Be(2);
        _player.Points.Single(point => point.MasterId == LucreId).Quantity.Should().Be(10_000);
        _player.Equipments.Single().CharacterId.Should().BeEmpty();
        _player.MemoryGems.Single().CharacterId.Should().BeEmpty();
    }

    [Fact(DisplayName = "Character limit break should accept only the tied material when the character names one")]
    public async Task Test2()
    {
        When("I limit break the character that names its own material with that material");
        _request.CharacterId = "c00000008";
        _request.CharacterIds = ["c00000009"];
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect one limit break");
        response.ShouldBeOk();
        _player.Characters.Single(character => character.CharacterId == "c00000008").LimitBreakCount.Should().Be(1);
    }

    [Theory(DisplayName = "Character limit break should refuse ")]
    [InlineData("a material of another attribute", "c00000003", new[] { "c00000006" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000006 (600270019002) cannot limit break character 600210201001.")]
    [InlineData("another character as a material", "c00000003", new[] { "c00000007" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000007 (600210301001) cannot limit break character 600210201001.")]
    [InlineData("a generic material for a character that names its own", "c00000008", new[] { "c00000005" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000005 (600270019001) cannot limit break character 600210201002.")]
    [InlineData("the character itself as a material", "c00000003", new[] { "c00000003" }, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000003 needs other characters, each named once.")]
    [InlineData("no materials", "c00000003", new string[0], "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000003 needs other characters, each named once.")]
    [InlineData("a starting character as a material", "c00000003", new[] { "c00000002" }, "CharacterNotRemovable", "This character cannot be sold or used up.", "Character c00000002 is one of the starting characters.")]
    [InlineData("a character the player does not have", "c00000003", new[] { "c00000099" }, "CharacterNotFound", "The player does not have this character.", null)]
    public async Task Test3(string _, string characterId, string[] materialIds, string code, string title, string? detail)
    {
        Given("a request with those characters");
        _request.CharacterId = characterId;
        _request.CharacterIds = [.. materialIds];

        When("I limit break");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect the following error and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character limit break should refuse a locked material")]
    public async Task Test4()
    {
        Given("the copy is locked");
        _player = _player with { Characters = [.. _player.Characters.Select(c => c.CharacterId == "c00000004" ? c with { IsLocked = true } : c)] };

        When("I limit break with it");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect a locked refusal");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CharacterLocked", "The character is locked. Unlock it first.", "Character c00000004 is locked.");
    }

    [Fact(DisplayName = "Character limit break should refuse a material that is in a party")]
    public async Task Test5()
    {
        Given("the copy is in a party");
        _player = _player with { Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000001", SubCharacterId = "c00000004" }] }] };

        When("I limit break with it");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect an in-party refusal");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CharacterInParty", "The character is in a party. Take it out of every party first.", "Character c00000004 is in a party.");
    }

    [Theory(DisplayName = "Character limit break should refuse going past six when ")]
    [InlineData("the character is at six", 6, "CharacterLimitBreakAtMaximum", "This character is already at its highest limit break.", "Character c00000003 has 6 limit breaks.")]
    [InlineData("two materials would pass six", 5, "CharacterMaterialsInvalid", "These characters cannot be used this way.", "Character c00000003 has 5 limit breaks and cannot take 2 more.")]
    public async Task Test6(string _, int limitBreakCount, string code, string title, string detail)
    {
        Given("the character with that many limit breaks");
        _player = _player with { Characters = [.. _player.Characters.Select(c => c.CharacterId == "c00000003" ? c with { LimitBreakCount = limitBreakCount } : c)] };

        When("I limit break it with two materials");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(code, title, detail);
    }

    [Fact(DisplayName = "Character limit break should refuse when the player cannot pay the lucre")]
    public async Task Test7()
    {
        Given("only 9,999 lucre");
        _player = _player with { Points = [Balance(LucreId, 9_999)] };

        When("I limit break with two materials");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect a lucre refusal and both materials kept");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("LucreInsufficient", "The player does not have enough lucre.");
        _player.Characters.Should().HaveCount(7);
    }

    [Fact(DisplayName = "Character limit break should send the progress of the limit break missions, one for each material")]
    public async Task Test8()
    {
        Given("a mission for limit breaking characters");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.LimitBreakCharacter);

        When("I send the request");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect the mission's new progress in the reply");
        var reply = await response.ReadGameContentAsAsync<TestCharacterGrowthResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(2);
    }

    [Fact(DisplayName = "Character limit break should count the mission for limit breaking one named ally once for each material")]
    public async Task Test9()
    {
        Given("a mission for limit breaking any version of the target's ally");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.LimitBreakCharacterIdentity, TargetIdentityId.ToString(CultureInfo.InvariantCulture));

        When("I limit break the character with two materials");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect the mission at two");
        var reply = await response.ReadGameContentAsAsync<TestCharacterGrowthResponseViewModel>();
        reply.Missions.ShouldReportCountedMission(2);
    }

    [Fact(DisplayName = "Character limit break should not count the mission for limit breaking another ally")]
    public async Task Test10()
    {
        Given("a mission for limit breaking an ally the target is not");
        _masterDataProviderMock.SetUpCountedMission(MissionTypes.LimitBreakCharacterIdentity, "600100010101");

        When("I limit break the character");
        var response = await _httpClient.PostGameAsync("/api/character/limitbreak", _request, Defaults.PlayerId);

        Then("I expect the mission left out of the reply");
        var missions = (await response.ReadGameContentAsAsync<TestCharacterGrowthResponseViewModel>()).Missions;
        missions.Should().NotContain(mission => mission.MasterMissionId == TestMissionMasterData.CountedMissionId);
    }
}
