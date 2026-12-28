using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Tests.TestModels.Users;
using Gareth.Api.Users;
using Gareth.Domain.Characters;
using Gareth.Domain.Players;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Users;

public class UserGetsSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long AvatarWeaponId = 3201000032;
    private const long CompanionWeaponId = 3201000021;
    private const long SecondCompanionWeaponId = 3201000002;
    private const long FemaleAvatarWeaponId = 3201000050;
    private const int LanceWeaponType = 8;
    private const int KnifeWeaponType = 7;
    private const long RankingEventId = 320000001001;
    private const long RankingEpisodeId = 200000032001;
    private const long RankingRewardGroupId = 420054100001;
    private const long KeptLanceId = 3201000051;
    private const long DuffleOnlyLanceId = 3201000045;
    private const long KeptKnifeId = 3201000068;
    private const long HawkeyeIdentity = 600100021201;
    private const long DuffleIdentity = 600100011103;
    private const long BattleChapterId = 1101001;
    private const long BattleEpisodeId = 1101;
    private const int Fire = 4;
    private const string HelperCharacterId = "c00000003";
    private const long HelperMasterCharacterId = 600100140001;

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

    public UserGetsSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(AvatarWeaponId)).Returns(LanceWeaponType);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(CompanionWeaponId)).Returns(KnifeWeaponType);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(SecondCompanionWeaponId)).Returns(LanceWeaponType);

        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 0, 0, 0, 0, 0, 0, 0, 0, 0));



        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "User gets should answer every table of the client's request as an array")]
    public async Task Test1()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect these table keys");
        var body = await response.ReadGameContentAsAsync<Dictionary<string, JsonElement>>();
        body.Keys.Should().BeEquivalentTo(
            "code", "items", "characters", "memoryGems", "equipments", "multiParties", "parties", "points",
            "supportParties", "costumes", "weapons", "weaponLevels", "linkLevels", "questChapters", "questStatuses",
            "questEpisodeTickets", "stamps", "titles", "tutorials", "exchanges", "lotteries", "bingoMissionSheets",
            "rankingParties", "abysses", "abyssTickets", "abyssCharacters", "tokens");

        Then("I expect every table to be an array, since the client's repositories iterate them");
        body.Where(field => field.Value.ValueKind != JsonValueKind.Array).Should()
            .OnlyContain(field => field.Key == "code");
    }

    [Fact(DisplayName = "User gets should return the avatar, both companions, their weapons and parties one to seven")]
    public async Task Test2()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the starter roster the tutorial battle needs");
        await response.ShouldBeOkWithGameResponseAsync(new UserGetsResponseViewModel
        {
            Characters =
            [
                StarterCharacter(StarterRoster.AvatarCharacterId, 600211101001, 1, AvatarWeaponId),
                StarterCharacter(StarterRoster.CompanionCharacterId, 600210305001, 3, CompanionWeaponId),
                StarterCharacter(StarterRoster.SecondCompanionCharacterId, 600211103001, 2, SecondCompanionWeaponId),
            ],
            Weapons =
            [
                new WeaponStructViewModel(AvatarWeaponId, Defaults.RegisteredAtGameTime),
                new WeaponStructViewModel(CompanionWeaponId, Defaults.RegisteredAtGameTime),
                new WeaponStructViewModel(SecondCompanionWeaponId, Defaults.RegisteredAtGameTime),
            ],
            WeaponLevels =
            [
                new WeaponLevelStructViewModel(KnifeWeaponType, 0, 1),
                new WeaponLevelStructViewModel(LanceWeaponType, 0, 1),
            ],
            Parties = [.. Enumerable.Range(1, Player.PartyMaxCount).Select(PartyWithAvatar)],
            MultiParties = ExpectedViewModels.StarterMultiParties(),
            SupportParties = [ExpectedViewModels.StarterSupportParty()],
            Lotteries =
            [
                new LotteryStructViewModel(
                    Player.TutorialLotteryId, 0, 0, Defaults.RegisteredAtGameTime, 0, 0, 0, Defaults.RegisteredAtGameTime),
            ],
            Stamps = [new StampStructViewModel(Player.PresetStampGroupId)],
        });
    }

    [Fact(DisplayName = "User gets should return the stored characters and parties instead of the starter set")]
    public async Task Test3()
    {
        Given("the player has drawn a character and set its own parties");
        _player = _player! with
        {
            Characters =
            [
                new CharacterDataModel
                {
                    CharacterId = "c00000003",
                    MasterCharacterId = 600210305001,
                    Rarity = 3,
                    MasterWeaponId = CompanionWeaponId,
                    RegisteredAt = Defaults.UtcNowUnixSeconds,
                },
            ],
            CharacterSequence = 3,
            Parties =
            [
                new PartyDataModel
                {
                    PartyId = 1,
                    Slots =
                    [
                        new PartySlotDataModel { MainCharacterId = "c00000003" },
                        new PartySlotDataModel { MainCharacterId = "c00000001" },
                        new PartySlotDataModel(),
                    ],
                },
            ],
            SelectedPartyId = 1,
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the drawn character and only the stored party");
        var body = await response.ReadGameContentAsAsync<UserGetsResponseViewModel>();
        body.Characters.Should().HaveCount(4);
        body.Characters.Should().ContainSingle(character => character.CharacterId == "c00000003");
        body.Parties.Should().ContainSingle();
        body.Parties[0].Slots.Select(slot => slot.MainCharacterId).Should()
            .BeEquivalentTo(["c00000003", "c00000001", string.Empty]);
    }

    [Fact(DisplayName = "User gets should return the player's completed tutorials")]
    public async Task Test4()
    {
        Given("the player has completed two tutorials");
        _player = _player! with { CompletedTutorialIds = [14001000001, 14001000002] };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the tutorials as master tutorial ids");
        var body = await response.ReadGameContentAsAsync<Dictionary<string, JsonElement>>();
        body["tutorials"].GetRawText().Should().Be(
            "[{\"masterTutorialId\":14001000001},{\"masterTutorialId\":14001000002}]");
    }

    [Fact(DisplayName = "User gets should return bad request when no player has the user id")]
    public async Task Test5()
    {
        Given("no player has the user id");
        _player = default;

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "User gets should return the female avatar with her own weapon when the player chose female")]
    public async Task Test6()
    {
        Given("the player is female");
        _player = _player! with { Gender = 2 };
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(FemaleAvatarWeaponId)).Returns(KnifeWeaponType);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the female avatar and her weapon");
        var body = await response.ReadGameContentAsAsync<UserGetsResponseViewModel>();
        body.Characters.Should().ContainSingle(character => character.CharacterId == StarterRoster.AvatarCharacterId)
            .Which.Should().BeEquivalentTo(new { MasterCharacterId = 600211102001L, MasterWeaponId = FemaleAvatarWeaponId });
        body.Weapons.Select(weapon => weapon.MasterWeaponId).Should().Equal(
            FemaleAvatarWeaponId, CompanionWeaponId, SecondCompanionWeaponId);
    }

    [Fact(DisplayName = "User gets should return the equipment the player has")]
    public async Task Test7()
    {
        Given("a player with a locked helmet that the avatar wears");
        _player = _player! with
        {
            Equipments =
            [
                new EquipmentDataModel
                {
                    EquipmentId = "e00000001",
                    MasterEquipmentId = 3001001101,
                    Rarity = 3,
                    Level = 4,
                    Exp = 50,
                    MasterEquipmentMainOptionId = 3004010101,
                    SubOptions = [new() { MasterEquipmentSubOptionId = 3006010101, Value = 26, ValueUpCount = 1, IsDefault = true, IsHighStatus = true }],
                    CharacterId = "c00000001",
                    IsLocked = true,
                    RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                },
            ],
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the helmet as it was saved");
        var body = await response.ReadGameContentAsAsync<UserGetsResponseViewModel>();
        body.Equipments.Should().ContainSingle().Which.Should().BeEquivalentTo(new EquipmentStructViewModel(
            "e00000001",
            3001001101,
            3,
            50,
            4,
            3004010101,
            [new EquipmentSubOptionStructViewModel(3006010101, 26, 1, true, true)],
            "c00000001",
            true,
            Defaults.RegisteredAtGameTime,
            0));

        Then("I expect the avatar, and nobody else, to wear it");
        body.Characters.Where(character => character.EquipmentIds.Contains("e00000001"))
            .Select(character => character.CharacterId).Should().Equal("c00000001");
    }

    [Fact(DisplayName = "User gets should return the items and points the player has")]
    public async Task Test8()
    {
        Given("a player with upgrade stones and lucre");
        _player = _player! with
        {
            Items = [new() { MasterId = 1050001, Quantity = 36 }],
            Points = [new() { MasterId = 401010001, Quantity = 1000 }],
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect both");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("items").GetRawText().Should().Be("""[{"masterItemId":1050001,"quantity":36}]""");
        body.GetProperty("points").GetRawText().Should().Be("""[{"masterPointId":401010001,"quantity":1000}]""");
    }

    [Fact(DisplayName = "User gets should return the player's shop exchange counts")]
    public async Task Test9()
    {
        Given("a player who bought two candies in the Lucre Shop");
        _player = _player! with
        {
            Exchanges = [new() { MasterExchangeItemId = 42030001001, Count = 2, CountedAt = Defaults.UtcNowUnixSeconds }],
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the exchange with its count and when it was counted");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("exchanges").GetRawText().Should().Be(
            $$"""[{"masterExchangeItemId":42030001001,"count":2,"countedAt":{{Defaults.UtcNowUnixSeconds}}}]""");
    }

    [Fact(DisplayName = "User gets should return the player's memory gems, and the gem each character wears")]
    public async Task Test10()
    {
        Given("a player whose avatar wears a level 2 gem");
        _player = _player! with
        {
            MemoryGems =
            [
                new() { MemoryGemId = "m00000001", MasterMemoryGemId = 4001110001, Exp = 26, Level = 2, CharacterId = "c00000001", RegisteredAt = Defaults.UtcNowUnixSeconds },
            ],
            MemoryGemSequence = 1,
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the gem, and the avatar naming it");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("memoryGems").GetRawText().Should().Be(
            $$"""[{"memoryGemId":"m00000001","masterMemoryGemId":4001110001,"exp":26,"level":2,"limitBreakCount":0,"characterId":"c00000001","isLocked":false,"registeredAt":{{Defaults.UtcNowUnixSeconds}}}]""");
        body.GetProperty("characters").EnumerateArray()
            .Select(character => (character.GetProperty("characterId").GetString(), character.GetProperty("memoryGemId").GetString()))
            .Should().Contain(("c00000001", "m00000001")).And.Contain(("c00000002", string.Empty));
    }

    [Fact(DisplayName = "User gets should return a support party with the avatar in every attribute slot, since the ally sell and limit break screens hang without one")]
    public async Task Test11()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect one support party with slots for attributes 1 to 9, each holding the avatar");
        var body = await response.ReadGameJsonAsync();
        var slots = body.GetProperty("supportParties").EnumerateArray().Should().ContainSingle().Subject.GetProperty("slots");
        slots.EnumerateArray()
            .Select(slot => (slot.GetProperty("attribute").GetInt32(), slot.GetProperty("characterId").GetString(), slot.GetProperty("score").GetInt64()))
            .Should().Equal(Enumerable.Range(1, 9).Select(attribute => (attribute, (string?)"c00000001", 0L)));
    }

    [Theory(DisplayName = "User gets should give a candy, once, to a player who passed 1-6 on an older server without one, since 1-7 asks for it, when the player ")]
    [InlineData("has cleared 1-6 only", new[] { 210010001106 }, 0, 1)]
    [InlineData("has cleared 1-6 only and has a candy", new[] { 210010001106 }, 2, 2)]
    [InlineData("has cleared 1-7 too", new[] { 210010001106, 210010001107 }, 0, 0)]
    [InlineData("has not cleared 1-6", new long[0], 0, 0)]
    public async Task Test12(string _, long[] clearedChapterIds, int owned, int expected)
    {
        Given("a player with these quests cleared");
        _player = _player! with
        {
            Items = owned > 0 ? [new() { MasterId = 1010001, Quantity = owned }] : [],
            QuestChapters = [.. clearedChapterIds.Select(id => new QuestChapterDataModel { MasterQuestChapterId = id, PlayCount = 1, ClearCount = 1 })],
        };

        When("I request the user");
        var response = await GetUserAsync();

        Then("I expect this many candies in the answer");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("items").EnumerateArray().Sum(item => item.GetProperty("quantity").GetInt32()).Should().Be(expected);

        Then("I expect the player to be saved only when the candy was given");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Single().Quantity == 1)),
            Times.Exactly(expected == owned ? 0 : 1));
    }

    [Fact(DisplayName = "User gets should return each open abyss's run, tries and allies in use, and a fresh run for an abyss the player has never entered")]
    public async Task Test13()
    {
        Given("an open abyss the player is in, with the avatar used once, an open abyss never entered, and a closed one");
        _masterDataProviderMock
            .Setup(a => a.Abysses())
            .Returns(
            [
                new AbyssMasterInfo(900100000002, 200000041010, 100, 10, 2, 5, 2, ReleaseWindow.Always),
                new AbyssMasterInfo(900100000003, 200000041011, 100, 10, 2, 5, 2, ReleaseWindow.Always),
                new AbyssMasterInfo(900100000001, 200000041001, 30, 3, 2, 5, 2, ReleaseWindow.Never),
            ]);
        _player = _player! with
        {
            Abysses =
            [
                new()
                {
                    MasterAbyssId = 900100000002,
                    IsChallenging = true,
                    IsSectionStarted = true,
                    QuestStage = 2,
                    CursorMasterQuestChapterId = 210041010102,
                    MaxMasterQuestChapterId = 210041010102,
                    StartedAt = Defaults.UtcNowUnixSeconds,
                    ChallengeCount = 1,
                    LastChallengedAt = Defaults.UtcNowUnixSeconds,
                    Characters = [new() { CharacterId = "c00000001", MasterCharacterId = 600210101001, UseCount = 1 }],
                },
            ],
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect both open abysses, the entered one as stored, and the avatar in use there");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("abysses").GetRawText().Should().Be(
            $$"""[{"masterAbyssId":900100000002,"isChallenging":true,"isSectionStarted":true,"clearedSectionQuestNumber":0,"bossDamage":0,"questStage":2,"maxMasterQuestChapterId":210041010102,"cursorMasterQuestChapterId":210041010102,"abyssStartedAt":{{Defaults.UtcNowUnixSeconds}}},"""
            + """{"masterAbyssId":900100000003,"isChallenging":false,"isSectionStarted":false,"clearedSectionQuestNumber":0,"bossDamage":0,"questStage":1,"maxMasterQuestChapterId":0,"cursorMasterQuestChapterId":0,"abyssStartedAt":0}]""");
        body.GetProperty("abyssTickets").GetRawText().Should().Be(
            $$"""[{"masterAbyssId":900100000002,"challengeCount":1,"recoveryChallengeCount":0,"dailyRecoveryChallengeCount":0,"lastChallengedAt":{{Defaults.UtcNowUnixSeconds}},"lastRecoveredAt":0},"""
            + """{"masterAbyssId":900100000003,"challengeCount":0,"recoveryChallengeCount":0,"dailyRecoveryChallengeCount":0,"lastChallengedAt":0,"lastRecoveredAt":0}]""");
        body.GetProperty("abyssCharacters").GetRawText().Should().Be(
            """[{"characterId":"c00000001","masterAbyssId":900100000002,"masterCharacterId":600210101001,"useCount":1}]""");
    }

    [Fact(DisplayName = "User gets should pay the rank reward of a ranked event whose results are out, once, as a ranking reward gift")]
    public async Task Test14()
    {
        Given("a ranked event whose results are out, where the player ranks first, and 300 gems for first place");
        _masterDataProviderMock
            .Setup(a => a.Events())
            .Returns([new EventMasterInfo(RankingEventId, RankingEpisodeId, EventMasterInfo.RankingType, true, ReleaseWindow.Always, ReleaseWindow.Always)]);
        _masterDataProviderMock
            .Setup(a => a.RankingRewardsOf(RankingEventId))
            .Returns([new RankingRewardMasterInfo(340000100111, 1, 1, RankingRewardGroupId)]);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(RankingRewardGroupId))
            .Returns([new QuestRewardMasterInfo(415410000101, RankingRewardGroupId, RewardType.Gem, 0, 300)]);
        _player = _player! with
        {
            Rankings =
            [
                new RankingDataModel
                {
                    MasterEventId = RankingEventId,
                    Best = new RankingRunDataModel { MasterQuestEpisodeId = RankingEpisodeId, TotalScore = 9000, AchievedAt = Defaults.RegisteredAtUnixSeconds },
                },
            ],
        };
        _gameDatabaseProviderMock.Setup(a => a.ListRankedPlayersAsync(It.IsAny<long>())).ReturnsAsync(() => [_player!]);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the gems held as a ranking reward, the reward settled, and the event's seven ranking parties sent");
        response.ShouldBeOk();
        var saved = _gameDatabaseProviderMock.Invocations
            .Where(invocation => invocation.Method.Name == nameof(IGameDatabaseProvider.UpdatePlayerAsync))
            .Select(invocation => invocation.Arguments[0]).OfType<PlayerDataModel>().First();
        saved.Gifts.Should().ContainSingle().Which.Should().Match<GiftDataModel>(gift =>
            gift.RewardType == (int)RewardType.Gem && gift.ItemCount == 300 && gift.MasterReasonId == Player.RankingRewardReasonId);
        saved.Rankings.Single().IsRewarded.Should().BeTrue();
        var body = await response.ReadGameContentAsAsync<Dictionary<string, JsonElement>>();
        body["rankingParties"].GetArrayLength().Should().Be(7);
    }

    [Fact(DisplayName = "User gets should pay no rank reward while a ranked event's results are not out")]
    public async Task Test15()
    {
        Given("a ranked event whose results are not out, where the player has a score");
        _masterDataProviderMock
            .Setup(a => a.Events())
            .Returns([new EventMasterInfo(RankingEventId, RankingEpisodeId, EventMasterInfo.RankingType, true, ReleaseWindow.Always, ReleaseWindow.Never)]);
        _player = _player! with
        {
            Rankings = [new RankingDataModel { MasterEventId = RankingEventId, Best = new RankingRunDataModel { TotalScore = 9000 } }],
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect no gifts, and no other players read");
        response.ShouldBeOk();
        _gameDatabaseProviderMock.Verify(a => a.ListRankedPlayersAsync(It.IsAny<long>()), Times.Never());
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(saved => saved.Gifts.Count > 0)), Times.Never());
    }

    [Fact(DisplayName = "User gets should send the power of each party, co-op party and support ally worked out from the game's stats")]
    public async Task Test16()
    {
        Given("a new player whose avatar has 1,800 HP in the game data");
        _masterDataProviderMock.SetUpPower(TestPowerMasterData.AvatarMasterCharacterId, 1800);

        When("I get the user");
        var response = await GetUserAsync();

        Then("I expect the avatar to show 1,800 power in party one, co-op party one and every support slot");
        var body = await response.ReadGameContentAsAsync<UserGetsResponseViewModel>();
        body.Parties[0].Slots[0].MainScore.Should().Be(1800);
        body.Parties[0].Score.Should().Be(1800);
        body.MultiParties[0].Score.Should().Be(1800);
        body.SupportParties.Single().Slots.Should().OnlyContain(slot => slot.Score == 1800);
    }

    [Fact(DisplayName = "User gets should send the kept weapons, the worn ones and the lock")]
    public async Task Test17()
    {
        Given("the avatar locked with a custom lance, and two more custom weapons kept");
        _player = _player! with
        {
            Weapons =
            [
                new() { MasterWeaponId = KeptLanceId, RegisteredAt = Defaults.RegisteredAtUnixSeconds + 60 },
                new() { MasterWeaponId = DuffleOnlyLanceId, RegisteredAt = Defaults.RegisteredAtUnixSeconds + 60 },
                new() { MasterWeaponId = KeptKnifeId, RegisteredAt = Defaults.RegisteredAtUnixSeconds + 60 },
            ],
            StarterCharacters = [new CharacterDataModel { CharacterId = StarterRoster.AvatarCharacterId, Level = 1, MasterWeaponId = KeptLanceId, IsLocked = true }],
        };
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(KeptLanceId)).Returns(LanceWeaponType);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(DuffleOnlyLanceId)).Returns(LanceWeaponType);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(KeptKnifeId)).Returns(KnifeWeaponType);

        When("I get the user");
        var response = await GetUserAsync();

        Then("I expect the custom lance worn, every weapon owned once and the lock");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        var avatar = body.GetProperty("characters").EnumerateArray().Single(character =>
            character.GetProperty("characterId").GetString() == StarterRoster.AvatarCharacterId);
        avatar.GetProperty("masterWeaponId").GetInt64().Should().Be(KeptLanceId);
        avatar.GetProperty("isLocked").GetBoolean().Should().BeTrue();
        body.GetProperty("weapons").EnumerateArray().Select(weapon => weapon.GetProperty("masterWeaponId").GetInt64())
            .Should().BeEquivalentTo([KeptLanceId, CompanionWeaponId, SecondCompanionWeaponId, DuffleOnlyLanceId, KeptKnifeId]);
        body.GetProperty("weaponLevels").EnumerateArray().Select(level => level.GetProperty("weaponType").GetInt32())
            .Should().BeEquivalentTo([LanceWeaponType, KnifeWeaponType]);
    }

    [Fact(DisplayName = "User gets should send a link level for each owned identity with link levels, stored or new")]
    public async Task Test18()
    {
        Given("a player whose Duffle level is stored and who owns a Hawkeye with no stored level");
        _player = _player! with
        {
            Characters = [TestCharacterGrowthMasterData.Character("c00000003", TestCharacterGrowthMasterData.StarFiveMasterId, rarity: 5)],
            CharacterSequence = 3,
            LinkLevels = [new LinkLevelDataModel { MasterIdentityId = DuffleIdentity, Exp = 10, Level = 2, ReceivedLevel = 2 }],
        };
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long id) => new CharacterMasterInfo(id, 3, 0, MasterIdentityId: id == TestCharacterGrowthMasterData.StarFiveMasterId ? HawkeyeIdentity : 0));
        _masterDataProviderMock
            .Setup(a => a.LinkLevelsOf(It.IsAny<long>()))
            .Returns((long identityId) =>
            [
                new(identityId, 1, 0, 420023000009),
                new(identityId, 2, 10, 420023000001),
                new(identityId, 3, 30, 420023000002),
            ]);

        When("I get the user");
        var response = await GetUserAsync();

        Then("I expect Duffle as stored and Hawkeye new");
        response.ShouldBeOk();
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("linkLevels").EnumerateArray().Select(level => level.GetProperty("masterIdentityId").GetInt64())
            .Should().Equal(DuffleIdentity, HawkeyeIdentity);
    }

    [Fact(DisplayName = "User gets should send the battle in progress as a quest status, so the game offers to resume it after a restart")]
    public async Task Test19()
    {
        Given("a battle in progress on party 3, with a revive used, two enemies, a drop on the second, and Riesz's Fire helper");
        GivenABattleInProgress(TestFriends.Riesz);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect one quest status with the chapter, its episode, the party, the boosts, the revive, every enemy with its drops, and Riesz's helper");
        response.ShouldBeOk();
        var statuses = (await response.ReadGameJsonAsync()).GetProperty("questStatuses");
        statuses.GetArrayLength().Should().Be(1);
        var status = statuses[0];
        status.GetProperty("masterQuestChapterId").GetInt64().Should().Be(BattleChapterId);
        status.GetProperty("masterQuestEpisodeId").GetInt64().Should().Be(BattleEpisodeId);
        status.GetProperty("partyId").GetInt32().Should().Be(3);
        status.GetProperty("boostItemIds").GetRawText().Should().Be("[3001]");
        status.GetProperty("continueCount").GetInt32().Should().Be(1);
        status.GetProperty("enemies").GetRawText().Should().Be(
            """[{"enemyId":1,"masterEnemyId":700205073001,"masterQuestDropGroupId":0,"masterQuestDropIds":[],"damage":0,"isRandom":false,"appearCount":0,"defeatCount":0},"""
            + """{"enemyId":2,"masterEnemyId":700205073002,"masterQuestDropGroupId":2017002,"masterQuestDropIds":[2017002001],"damage":0,"isRandom":true,"appearCount":2,"defeatCount":0}]""");
        var helper = status.GetProperty("friendSupporters").EnumerateArray().Single();
        helper.GetProperty("userId").GetInt64().Should().Be(TestFriends.UserIdOf(TestFriends.Riesz));
        helper.GetProperty("attribute").GetInt32().Should().Be(Fire);
        helper.GetProperty("characters")[0].GetProperty("characterId").GetString().Should().Be(HelperCharacterId);
        status.GetProperty("questMultiRoomId").GetString().Should().BeEmpty();
        status.GetProperty("assetHash").GetString().Should().BeEmpty();
    }

    [Fact(DisplayName = "User gets should leave out a helper who is no longer a friend when it sends the battle in progress")]
    public async Task Test20()
    {
        Given("a battle in progress with Duran's helper, though Duran is only an application");
        GivenABattleInProgress(TestFriends.Duran);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the battle with no helper");
        response.ShouldBeOk();
        var status = (await response.ReadGameJsonAsync()).GetProperty("questStatuses")[0];
        status.GetProperty("friendSupporters").GetArrayLength().Should().Be(0);
    }

    [Theory(DisplayName = "User gets should send no quest status when ")]
    [InlineData("no battle is in progress", false)]
    [InlineData("the battle was started on an older server that kept no enemy list", true)]
    public async Task Test21(string _, bool hasOldBattle)
    {
        Given("a player with no battle, or an old one that only kept its drops");
        _player = _player! with
        {
            QuestBattle = hasOldBattle
                ? new QuestBattleDataModel { MasterQuestChapterId = BattleChapterId, Enemies = [new QuestEnemyDropsDataModel { EnemyId = 2, MasterQuestDropIds = [2017002001] }] }
                : null,
        };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect no quest status, so the game goes straight home");
        response.ShouldBeOk();
        (await response.ReadGameJsonAsync()).GetProperty("questStatuses").GetArrayLength().Should().Be(0);
    }

    [Fact(DisplayName = "User gets should send the power of the helper in the battle in progress, worked out from the game's stats")]
    public async Task Test22()
    {
        Given("a battle in progress with Riesz's Fire helper, whose character has 2,200 HP in the game data");
        GivenABattleInProgress(TestFriends.Riesz);
        _masterDataProviderMock.SetUpPower(HelperMasterCharacterId, 2200);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the helper to show 2,200 power");
        var status = (await response.ReadGameJsonAsync()).GetProperty("questStatuses")[0];
        status.GetProperty("friendSupporters")[0].GetProperty("score").GetInt64().Should().Be(2200);
    }

    [Fact(DisplayName = "User gets should return the preset stamps and every stamp group the player was given")]
    public async Task Test23()
    {
        Given("the player was given two stamp groups from login bonuses");
        _player = _player! with { StampGroupIds = [63002000308, 63002000303] };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the preset group first, then the two given groups");
        var body = await response.ReadGameContentAsAsync<UserGetsResponseViewModel>();
        body.Stamps.Should().Equal(
            new StampStructViewModel(Player.PresetStampGroupId),
            new StampStructViewModel(63002000308),
            new StampStructViewModel(63002000303));
    }

    [Fact(DisplayName = "User gets should return every title the player owns")]
    public async Task Test24()
    {
        Given("the player owns two titles");
        _player = _player! with { TitleIds = [15001010002, 15001010007] };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect both titles");
        var body = await response.ReadGameContentAsAsync<UserGetsResponseViewModel>();
        body.Titles.Should().Equal(new TitleStructViewModel(15001010002), new TitleStructViewModel(15001010007));
    }

    #region Helpers

    private void GivenABattleInProgress(long helper)
    {
        _player = _player! with
        {
            QuestBattle = new QuestBattleDataModel
            {
                MasterQuestChapterId = BattleChapterId,
                Enemies = [new QuestEnemyDropsDataModel { EnemyId = 2, MasterQuestDropIds = [2017002001] }],
                ContinueCount = 1,
                PartyId = 3,
                BoostItemIds = [3001],
                Roster =
                [
                    new QuestEnemyDataModel { EnemyId = 1, MasterEnemyId = 700205073001 },
                    new QuestEnemyDataModel { EnemyId = 2, MasterEnemyId = 700205073002, MasterQuestDropGroupId = 2017002, IsRandom = true, AppearCount = 2 },
                ],
                Helpers = [new QuestHelperDataModel { Friend = helper, Attribute = Fire }],
            },
        };
        _gameDatabaseProviderMock.SetUpFriends(
            () => [_player!, .. TestFriends.Players().Where(player => player.Number != Defaults.AccountNumber).Select(WithAFireHelper)],
            TestFriends.Friendships);
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(new QuestChapterMasterInfo(BattleChapterId, BattleEpisodeId, 0, 0, 0, 0, 0, 0, 0, 0));
    }

    private static PlayerDataModel WithAFireHelper(PlayerDataModel friend) => friend with
    {
        Characters =
        [
            new CharacterDataModel
            {
                CharacterId = HelperCharacterId,
                MasterCharacterId = HelperMasterCharacterId,
                Rarity = 4,
                Level = 30,
                RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            },
        ],
        CharacterSequence = 3,
        SupportSlots = [new SupportPartySlotDataModel { Attribute = Fire, CharacterId = HelperCharacterId }],
    };

    private Task<HttpResponseMessage> GetUserAsync() =>
        _httpClient.PostGameAsync("/api/user/gets", _request, Defaults.PlayerId);

    private static CharacterStructViewModel StarterCharacter(string characterId, long masterCharacterId, int rarity, long masterWeaponId) =>
        new(
            characterId,
            masterCharacterId,
            rarity,
            0,
            StarterRoster.StarterLevel,
            0,
            masterWeaponId,
            0,
            [],
            [],
            string.Empty,
            [],
            [],
            false,
            Defaults.RegisteredAtGameTime);

    private static PartyStructViewModel PartyWithAvatar(int partyId) =>
        new(
            partyId,
            [
                new PartySlotStructViewModel(StarterRoster.AvatarCharacterId, string.Empty, 0, 0),
                new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0),
                new PartySlotStructViewModel(string.Empty, string.Empty, 0, 0),
            ],
            [],
            0,
            0,
            0);

    #endregion
}
