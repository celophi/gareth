using System.Text.Json.Nodes;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Characters;

public class CharacterSetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AvatarMasterCharacterId = 600211101001;
    private const long AvatarIdentityId = 600100011101;
    private const long AvatarLanceId = 3201000032;
    private const long CompanionMasterCharacterId = 600210305001;
    private const long CompanionKnifeId = 3201000021;
    private const long DuffleMasterCharacterId = 600211103001;
    private const long DuffleIdentityId = 600100011103;
    private const long DuffleLanceId = 3201000002;
    private const long CustomLanceId = 3201000051;
    private const long DuffleOnlyLanceId = 3201000045;
    private const long CustomKnifeId = 3201000068;
    private const long ShopLanceId = 3201000052;
    private const int KnifeWeaponType = 7;
    private const int LanceWeaponType = 8;
    private const long StrategyId = 620100000001;

    private static readonly Dictionary<long, WeaponMasterInfo> MasterWeapons = new[]
    {
        new WeaponMasterInfo(AvatarLanceId, LanceWeaponType, AvatarIdentityId, 0),
        new WeaponMasterInfo(CompanionKnifeId, KnifeWeaponType, 0, 0),
        new WeaponMasterInfo(DuffleLanceId, LanceWeaponType, 0, 0),
        new WeaponMasterInfo(CustomLanceId, LanceWeaponType, 0, WeaponMasterInfo.AllRarityCustomWeaponType),
        new WeaponMasterInfo(DuffleOnlyLanceId, LanceWeaponType, DuffleIdentityId, WeaponMasterInfo.AllRarityCustomWeaponType),
        new WeaponMasterInfo(CustomKnifeId, KnifeWeaponType, 0, WeaponMasterInfo.AllRarityCustomWeaponType),
        new WeaponMasterInfo(ShopLanceId, LanceWeaponType, 0, WeaponMasterInfo.AllRarityCustomWeaponType),
    }.ToDictionary(weapon => weapon.MasterWeaponId);

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

    private PlayerDataModel _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        Weapons =
        [
            new() { MasterWeaponId = CustomLanceId, RegisteredAt = Defaults.RegisteredAtUnixSeconds + 60 },
            new() { MasterWeaponId = DuffleOnlyLanceId, RegisteredAt = Defaults.RegisteredAtUnixSeconds + 60 },
            new() { MasterWeaponId = CustomKnifeId, RegisteredAt = Defaults.RegisteredAtUnixSeconds + 60 },
        ],
    };

    private readonly TestCharacterSetsRequestViewModel _request = new() { Hdr = Defaults.Hdr };

    public CharacterSetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);
        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);
        _gameDatabaseProviderMock
            .Setup(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()))
            .Callback((PlayerDataModel saved) => _player = saved)
            .ReturnsAsync(PlayerSave.Saved);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => masterCharacterId switch
            {
                AvatarMasterCharacterId => new CharacterMasterInfo(AvatarMasterCharacterId, 1, AvatarLanceId, MasterIdentityId: AvatarIdentityId),
                CompanionMasterCharacterId => new CharacterMasterInfo(CompanionMasterCharacterId, 3, CompanionKnifeId),
                _ => new CharacterMasterInfo(DuffleMasterCharacterId, 2, DuffleLanceId, MasterIdentityId: DuffleIdentityId),
            });
        _masterDataProviderMock
            .Setup(a => a.FindWeapon(It.IsAny<long>()))
            .Returns((long masterWeaponId) => MasterWeapons.GetValueOrDefault(masterWeaponId));
        _masterDataProviderMock
            .Setup(a => a.WeaponTypeOf(It.IsAny<long>()))
            .Returns((long masterWeaponId) => MasterWeapons[masterWeaponId].WeaponType);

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

    [Fact(DisplayName = "Character sets should give a character an owned weapon of its type, keep its old weapon and save it")]
    public async Task Test1()
    {
        Given("the avatar sent whole, as the game sends it, with the custom lance");
        _request.Characters = [Character(StarterRoster.AvatarCharacterId, AvatarMasterCharacterId, CustomLanceId)];

        When("I set the characters");
        var response = await _httpClient.PostGameAsync("/api/character/sets", _request, Defaults.PlayerId);

        Then("I expect the avatar back with the custom lance");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var characters = body.GetProperty("characters");
        characters.GetArrayLength().Should().Be(1);
        characters[0].GetProperty("characterId").GetString().Should().Be(StarterRoster.AvatarCharacterId);
        characters[0].GetProperty("masterWeaponId").GetInt64().Should().Be(CustomLanceId);
        characters[0].GetProperty("equipmentIds").GetArrayLength().Should().Be(0);
        body.ShouldContainNoNulls();

        Then("I expect the weapon saved and the avatar's own lance kept");
        _player.StarterCharacters.Single(starter => starter.CharacterId == StarterRoster.AvatarCharacterId)
            .MasterWeaponId.Should().Be(CustomLanceId);
        _player.Weapons.Select(weapon => weapon.MasterWeaponId).Should().Contain(AvatarLanceId);
    }

    [Fact(DisplayName = "Character sets should take a weapon off the character that wore it and send both")]
    public async Task Test2()
    {
        Given("Duffle wearing the custom lance");
        _player = _player with
        {
            StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.SecondCompanionCharacterId, Level = 1, MasterWeaponId = CustomLanceId }],
        };
        _request.Characters = [Character(StarterRoster.AvatarCharacterId, AvatarMasterCharacterId, CustomLanceId)];

        When("I give the custom lance to the avatar");
        var response = await _httpClient.PostGameAsync("/api/character/sets", _request, Defaults.PlayerId);

        Then("I expect the avatar with the custom lance and Duffle back on his own lance");
        response.ShouldBeOk();
        var characters = (await response.ReadGameJsonAsync()).GetProperty("characters");
        characters.GetArrayLength().Should().Be(2);
        characters[0].GetProperty("masterWeaponId").GetInt64().Should().Be(CustomLanceId);
        characters[1].GetProperty("characterId").GetString().Should().Be(StarterRoster.SecondCompanionCharacterId);
        characters[1].GetProperty("masterWeaponId").GetInt64().Should().Be(DuffleLanceId);
    }

    [Fact(DisplayName = "Character sets should save the lock and the strategies and give back a character's default weapon")]
    public async Task Test3()
    {
        Given("Duffle wearing his own lance only, locked with one strategy");
        _player = _player with
        {
            StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.SecondCompanionCharacterId, Level = 1, MasterWeaponId = DuffleOnlyLanceId }],
        };
        var duffle = Character(StarterRoster.SecondCompanionCharacterId, DuffleMasterCharacterId, DuffleLanceId);
        duffle!["isLocked"] = true;
        duffle["masterCharacterStrategyIds"] = new JsonArray(StrategyId);
        _request.Characters = [duffle];

        When("I set Duffle");
        var response = await _httpClient.PostGameAsync("/api/character/sets", _request, Defaults.PlayerId);

        Then("I expect Duffle locked with the strategy and his default lance, and all of it kept");
        response.ShouldBeOk();
        var character = (await response.ReadGameJsonAsync()).GetProperty("characters")[0];
        character.GetProperty("isLocked").GetBoolean().Should().BeTrue();
        character.GetProperty("masterCharacterStrategyIds").GetRawText().Should().Be($"[{StrategyId}]");
        character.GetProperty("masterWeaponId").GetInt64().Should().Be(DuffleLanceId);
        _player.StarterCharacters.Single().Should().Match<CharacterDataModel>(starter =>
            starter.IsLocked && starter.StrategyIds.SequenceEqual(new[] { StrategyId }) && starter.MasterWeaponId == DuffleLanceId);
    }

    [Fact(DisplayName = "User gets should send the kept weapons, the worn ones and the lock")]
    public async Task Test4()
    {
        Given("the avatar locked with the custom lance");
        _player = _player with
        {
            StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.AvatarCharacterId, Level = 1, MasterWeaponId = CustomLanceId, IsLocked = true }],
        };

        When("I get the user");
        var response = await _httpClient.PostGameAsync("/api/user/gets", new TestUserGetsRequestViewModel { Hdr = Defaults.Hdr }, Defaults.PlayerId);

        Then("I expect the custom lance worn, every weapon owned once and the lock");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var avatar = body.GetProperty("characters").EnumerateArray().Single(character =>
            character.GetProperty("characterId").GetString() == StarterRoster.AvatarCharacterId);
        avatar.GetProperty("masterWeaponId").GetInt64().Should().Be(CustomLanceId);
        avatar.GetProperty("isLocked").GetBoolean().Should().BeTrue();
        body.GetProperty("weapons").EnumerateArray().Select(weapon => weapon.GetProperty("masterWeaponId").GetInt64())
            .Should().BeEquivalentTo([CustomLanceId, CompanionKnifeId, DuffleLanceId, DuffleOnlyLanceId, CustomKnifeId]);
        body.GetProperty("weaponLevels").EnumerateArray().Select(level => level.GetProperty("weaponType").GetInt32())
            .Should().BeEquivalentTo([LanceWeaponType, KnifeWeaponType]);
    }

    [Theory(DisplayName = "Character sets should refuse ")]
    [InlineData("a weapon of another type", StarterRoster.AvatarCharacterId, AvatarMasterCharacterId, CustomKnifeId)]
    [InlineData("another character's own weapon", StarterRoster.AvatarCharacterId, AvatarMasterCharacterId, DuffleOnlyLanceId)]
    [InlineData("a weapon the player does not own", StarterRoster.AvatarCharacterId, AvatarMasterCharacterId, ShopLanceId)]
    [InlineData("another character's default weapon", StarterRoster.AvatarCharacterId, AvatarMasterCharacterId, DuffleLanceId)]
    [InlineData("a weapon that does not exist", StarterRoster.SecondCompanionCharacterId, DuffleMasterCharacterId, 1)]
    public async Task Test5(string _, string characterId, long masterCharacterId, long masterWeaponId)
    {
        Given("a character sent with that weapon");
        _request.Characters = [Character(characterId, masterCharacterId, masterWeaponId)];

        When("I set the characters");
        var response = await _httpClient.PostGameAsync("/api/character/sets", _request, Defaults.PlayerId);

        Then("I expect the weapon refused and nothing saved");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "CharacterWeaponInvalid", "This character cannot use this weapon.", $"Character {characterId} cannot use weapon {masterWeaponId}.");
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.IsAny<PlayerDataModel>()), Times.Never());
    }

    [Fact(DisplayName = "Character sets should refuse a character the player does not have")]
    public async Task Test6()
    {
        Given("a character id the player does not have");
        _request.Characters = [Character("c99999999", DuffleMasterCharacterId, DuffleLanceId)];

        When("I set the characters");
        var response = await _httpClient.PostGameAsync("/api/character/sets", _request, Defaults.PlayerId);

        Then("I expect the character not found");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync("CharacterNotFound", "The player does not have this character.");
    }

    [Fact(DisplayName = "Character sets should change nothing when sent no characters, and keep a character's settings when sent only its id")]
    public async Task Test7()
    {
        Given("a null entry and the avatar with only its id");
        _player = _player with
        {
            StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.AvatarCharacterId, Level = 1, MasterWeaponId = CustomLanceId, IsLocked = true }],
        };
        _request.Characters = [null, new JsonObject { ["characterId"] = StarterRoster.AvatarCharacterId }];

        When("I set the characters");
        var response = await _httpClient.PostGameAsync("/api/character/sets", _request, Defaults.PlayerId);

        Then("I expect the avatar unchanged");
        response.ShouldBeOk();
        var character = (await response.ReadGameJsonAsync()).GetProperty("characters")[0];
        character.GetProperty("masterWeaponId").GetInt64().Should().Be(CustomLanceId);
        character.GetProperty("isLocked").GetBoolean().Should().BeTrue();
    }

    #region Helpers

    private static JsonNode? Character(string characterId, long masterCharacterId, long masterWeaponId) => new JsonObject
    {
        ["characterId"] = characterId,
        ["masterCharacterId"] = masterCharacterId,
        ["rarity"] = 1,
        ["exp"] = 0,
        ["level"] = 1,
        ["limitBreakCount"] = 0,
        ["masterWeaponId"] = masterWeaponId,
        ["masterCostumeId"] = 0,
        ["masterManaBoardPanelIds"] = new JsonArray(),
        ["masterCharacterStrategyIds"] = new JsonArray(),
        ["memoryGemId"] = string.Empty,
        ["equipmentIds"] = new JsonArray(),
        ["statusItems"] = new JsonArray(),
        ["isLocked"] = false,
        ["registeredAt"] = Defaults.RegisteredAtUnixSeconds,
    };

    #endregion
}
