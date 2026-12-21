using Gareth.Api.Protocol;
using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Characters;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Signing;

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

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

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
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(AvatarWeaponId)).Returns(LanceWeaponType);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(CompanionWeaponId)).Returns(KnifeWeaponType);
        _masterDataProviderMock.Setup(a => a.WeaponTypeOf(SecondCompanionWeaponId)).Returns(LanceWeaponType);

        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 0, 0, 0, 0, 0, 0, 0, 0, 0));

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

    [Theory(DisplayName = "User gets should return bad request when the body is ")]
    [InlineData("not a packed game body", "not packed")]
    [InlineData("a packed JSON null", null)]
    public async Task Test7(string _, string? text)
    {
        Given("a request body the game protocol cannot read");
        var body = text is null
            ? Gareth.Api.Protocol.GameBodyCodec.Pack("null"u8.ToArray())
            : System.Text.Encoding.UTF8.GetBytes(text);
        var request = GameHttpRequest.Signed("/api/user/gets", body, Defaults.PlayerId);

        When("I get the user data");
        var response = await _httpClient.SendAsync(request, TestContext.Current.CancellationToken);

        Then("I expect bad request and no player lookup");
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
        _gameDatabaseProviderMock.Verify(a => a.GetPlayerByNumberAsync(It.IsAny<long>()), Times.Never());
    }

    [Fact(DisplayName = "User gets should return the equipment the player has")]
    public async Task Test8()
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
    public async Task Test9()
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
    public async Task Test21()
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
    public async Task Test22()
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
    public async Task Test23()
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
    public async Task Test20(string _, long[] clearedChapterIds, int owned, int expected)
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
    public async Task Test24()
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
    public async Task Test25()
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
            .Returns([new QuestRewardMasterInfo(415410000101, RankingRewardGroupId, QuestRewardMasterInfo.GemRewardType, 0, 300)]);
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
        _gameDatabaseProviderMock.Setup(a => a.ListPlayersAsync()).ReturnsAsync(() => [_player!]);

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the gems held as a ranking reward, the reward settled, and the event's seven ranking parties sent");
        response.ShouldBeOk();
        var saved = _gameDatabaseProviderMock.Invocations
            .Where(invocation => invocation.Method.Name == nameof(IGameDatabaseProvider.UpdatePlayerAsync))
            .Select(invocation => invocation.Arguments[0]).OfType<PlayerDataModel>().First();
        saved.Gifts.Should().ContainSingle().Which.Should().Match<GiftDataModel>(gift =>
            gift.RewardType == QuestRewardMasterInfo.GemRewardType && gift.ItemCount == 300 && gift.MasterReasonId == Player.RankingRewardReasonId);
        saved.Rankings.Single().IsRewarded.Should().BeTrue();
        var body = await response.ReadGameContentAsAsync<Dictionary<string, JsonElement>>();
        body["rankingParties"].GetArrayLength().Should().Be(7);
    }

    [Fact(DisplayName = "User gets should pay no rank reward while a ranked event's results are not out")]
    public async Task Test26()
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
        _gameDatabaseProviderMock.Verify(a => a.ListPlayersAsync(), Times.Never());
        _gameDatabaseProviderMock.Verify(a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(saved => saved.Gifts.Count > 0)), Times.Never());
    }

    #region Helpers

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
