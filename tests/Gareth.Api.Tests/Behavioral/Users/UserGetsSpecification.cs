using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Api.Tests.TestModels.Users;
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

    [Fact(DisplayName = "User gets should answer every table of the client's request, each as a list and none as null, since the client's repositories iterate them")]
    public async Task Test1()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect every table the client asks for, and no others, each as a list");
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Code.Should().Be(0);
        await response.ShouldContainNoNullsAsync();
    }

    [Fact(DisplayName = "User gets should return the avatar, both companions, their weapons and parties one to seven")]
    public async Task Test2()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the starter roster the tutorial battle needs");
        await response.ShouldBeOkWithGameResponseAsync(new TestUserGetsResponseViewModel
        {
            Characters =
            [
                StarterCharacter(StarterRoster.AvatarCharacterId, 600211101001, 1, AvatarWeaponId),
                StarterCharacter(StarterRoster.CompanionCharacterId, 600210305001, 3, CompanionWeaponId),
                StarterCharacter(StarterRoster.SecondCompanionCharacterId, 600211103001, 2, SecondCompanionWeaponId),
            ],
            Weapons =
            [
                new TestWeaponViewModel { MasterWeaponId = AvatarWeaponId, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                new TestWeaponViewModel { MasterWeaponId = CompanionWeaponId, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
                new TestWeaponViewModel { MasterWeaponId = SecondCompanionWeaponId, RegisteredAt = Defaults.RegisteredAtUnixSeconds },
            ],
            WeaponLevels =
            [
                new TestWeaponLevelViewModel { WeaponType = KnifeWeaponType, Exp = 0, Level = 1 },
                new TestWeaponLevelViewModel { WeaponType = LanceWeaponType, Exp = 0, Level = 1 },
            ],
            Parties = [.. Enumerable.Range(1, Player.PartyMaxCount).Select(PartyWithAvatar)],
            MultiParties = ExpectedViewModels.StarterMultiParties(),
            SupportParties = [ExpectedViewModels.StarterSupportParty()],
            Lotteries =
            [
                new TestLotteryViewModel
                {
                    MasterLotteryId = Player.TutorialLotteryId,
                    DrawCount = 0,
                    DrawDailyCount = 0,
                    LastDrawAt = Defaults.RegisteredAtUnixSeconds,
                    IssueRewardCount = 0,
                    Step = 0,
                    Point = 0,
                    RegisteredAt = Defaults.RegisteredAtUnixSeconds,
                },
            ],
            Stamps = [new TestStampViewModel { MasterMultiStampGroupId = Player.PresetStampGroupId }],
            Code = 0,
            Items = [],
            MemoryGems = [],
            Equipments = [],
            Points = [],
            Costumes = [],
            LinkLevels = [],
            QuestChapters = [],
            QuestStatuses = [],
            QuestEpisodeTickets = [],
            Titles = [],
            Tutorials = [],
            Exchanges = [],
            BingoMissionSheets = [],
            RankingParties = [],
            Abysses = [],
            AbyssTickets = [],
            AbyssCharacters = [],
            Tokens = [],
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Tutorials.Should().Equal(
            new TestTutorialViewModel { MasterTutorialId = 14001000001 },
            new TestTutorialViewModel { MasterTutorialId = 14001000002 });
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Equipments.Should().ContainSingle().Which.Should().BeEquivalentTo(new TestEquipmentViewModel
        {
            EquipmentId = "e00000001",
            MasterEquipmentId = 3001001101,
            Rarity = 3,
            Exp = 50,
            Level = 4,
            MasterEquipmentMainOptionId = 3004010101,
            SubOptions =
            [
                new TestEquipmentSubOptionViewModel
                {
                    MasterEquipmentSubOptionId = 3006010101,
                    Value = 26,
                    ValueUpCount = 1,
                    IsDefault = true,
                    IsHighStatus = true,
                },
            ],
            CharacterId = "c00000001",
            IsLocked = true,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
            MasterFixedEquipmentId = 0,
        });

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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Items.Should().Equal(new TestItemViewModel { MasterItemId = 1050001, Quantity = 36 });
        body.Points.Should().Equal(new TestPointViewModel { MasterPointId = 401010001, Quantity = 1000 });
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Exchanges.Should().Equal(
            new TestExchangeViewModel { MasterExchangeItemId = 42030001001, Count = 2, CountedAt = Defaults.UtcNowUnixSeconds });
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.MemoryGems.Should().Equal(
            new TestMemoryGemViewModel
            {
                MemoryGemId = "m00000001",
                MasterMemoryGemId = 4001110001,
                Exp = 26,
                Level = 2,
                LimitBreakCount = 0,
                CharacterId = "c00000001",
                IsLocked = false,
                RegisteredAt = Defaults.UtcNowUnixSeconds,
            });
        body.Characters
            .Select(character => (character.CharacterId, character.MemoryGemId))
            .Should().Contain(("c00000001", "m00000001")).And.Contain(("c00000002", string.Empty));
    }

    [Fact(DisplayName = "User gets should return a support party with the avatar in every attribute slot, since the ally sell and limit break screens hang without one")]
    public async Task Test11()
    {
        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect one support party with slots for attributes 1 to 9, each holding the avatar");
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        var slots = body.SupportParties.Should().ContainSingle().Subject.Slots;
        slots
            .Select(slot => (slot.Attribute, slot.CharacterId, slot.Score))
            .Should().Equal(Enumerable.Range(1, 9).Select(attribute => (attribute, "c00000001", 0L)));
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Items.Sum(item => item.Quantity).Should().Be(expected);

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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Abysses.Should().Equal(
            new TestAbyssViewModel
            {
                MasterAbyssId = 900100000002,
                IsChallenging = true,
                IsSectionStarted = true,
                ClearedSectionQuestNumber = 0,
                BossDamage = 0,
                QuestStage = 2,
                MaxMasterQuestChapterId = 210041010102,
                CursorMasterQuestChapterId = 210041010102,
                AbyssStartedAt = Defaults.UtcNowUnixSeconds,
            },
            new TestAbyssViewModel
            {
                MasterAbyssId = 900100000003,
                IsChallenging = false,
                IsSectionStarted = false,
                ClearedSectionQuestNumber = 0,
                BossDamage = 0,
                QuestStage = 1,
                MaxMasterQuestChapterId = 0,
                CursorMasterQuestChapterId = 0,
                AbyssStartedAt = 0,
            });
        body.AbyssTickets.Should().Equal(
            new TestAbyssTicketViewModel
            {
                MasterAbyssId = 900100000002,
                ChallengeCount = 1,
                RecoveryChallengeCount = 0,
                DailyRecoveryChallengeCount = 0,
                LastChallengedAt = Defaults.UtcNowUnixSeconds,
                LastRecoveredAt = 0,
            },
            new TestAbyssTicketViewModel
            {
                MasterAbyssId = 900100000003,
                ChallengeCount = 0,
                RecoveryChallengeCount = 0,
                DailyRecoveryChallengeCount = 0,
                LastChallengedAt = 0,
                LastRecoveredAt = 0,
            });
        body.AbyssCharacters.Should().Equal(
            new TestAbyssCharacterViewModel
            {
                CharacterId = "c00000001",
                MasterAbyssId = 900100000002,
                MasterCharacterId = 600210101001,
                UseCount = 1,
            });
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.RankingParties.Should().HaveCount(7);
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        var avatar = body.Characters.Single(character =>
            character.CharacterId == StarterRoster.AvatarCharacterId);
        avatar.MasterWeaponId.Should().Be(KeptLanceId);
        avatar.IsLocked.Should().BeTrue();
        body.Weapons.Select(weapon => weapon.MasterWeaponId)
            .Should().BeEquivalentTo([KeptLanceId, CompanionWeaponId, SecondCompanionWeaponId, DuffleOnlyLanceId, KeptKnifeId]);
        body.WeaponLevels.Select(level => level.WeaponType)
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
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.LinkLevels.Select(level => level.MasterIdentityId)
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
        var statuses = (await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>()).QuestStatuses;
        statuses.Should().HaveCount(1);
        var status = statuses[0];
        status.MasterQuestChapterId.Should().Be(BattleChapterId);
        status.MasterQuestEpisodeId.Should().Be(BattleEpisodeId);
        status.PartyId.Should().Be(3);
        status.BoostItemIds.Should().Equal(3001);
        status.ContinueCount.Should().Be(1);
        status.Enemies.Should().BeEquivalentTo(
            [
                new TestQuestEnemyViewModel
                {
                    EnemyId = 1,
                    MasterEnemyId = 700205073001,
                    MasterQuestDropGroupId = 0,
                    MasterQuestDropIds = [],
                    Damage = 0,
                    IsRandom = false,
                    AppearCount = 0,
                    DefeatCount = 0,
                },
                new TestQuestEnemyViewModel
                {
                    EnemyId = 2,
                    MasterEnemyId = 700205073002,
                    MasterQuestDropGroupId = 2017002,
                    MasterQuestDropIds = [2017002001],
                    Damage = 0,
                    IsRandom = true,
                    AppearCount = 2,
                    DefeatCount = 0,
                },
            ],
            options => options.WithStrictOrdering());
        var helper = status.FriendSupporters.Single();
        helper.UserId.Should().Be(TestFriends.UserIdOf(TestFriends.Riesz));
        helper.Attribute.Should().Be(Fire);
        helper.Characters[0].CharacterId.Should().Be(HelperCharacterId);
        status.QuestMultiRoomId.Should().BeEmpty();
        status.AssetHash.Should().BeEmpty();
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
        var status = (await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>()).QuestStatuses[0];
        status.FriendSupporters.Should().BeEmpty();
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
        (await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>()).QuestStatuses.Should().BeEmpty();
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
        var status = (await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>()).QuestStatuses[0];
        status.FriendSupporters[0].Score.Should().Be(2200);
    }

    [Fact(DisplayName = "User gets should return the preset stamps and every stamp group the player was given")]
    public async Task Test23()
    {
        Given("the player was given two stamp groups from login bonuses");
        _player = _player! with { StampGroupIds = [63002000308, 63002000303] };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect the preset group first, then the two given groups");
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Stamps.Should().Equal(
            new TestStampViewModel { MasterMultiStampGroupId = Player.PresetStampGroupId },
            new TestStampViewModel { MasterMultiStampGroupId = 63002000308 },
            new TestStampViewModel { MasterMultiStampGroupId = 63002000303 });
    }

    [Fact(DisplayName = "User gets should return every title the player owns")]
    public async Task Test24()
    {
        Given("the player owns two titles");
        _player = _player! with { TitleIds = [15001010002, 15001010007] };

        When("I get the user data");
        var response = await GetUserAsync();

        Then("I expect both titles");
        var body = await response.ReadGameContentAsAsync<TestUserGetsResponseViewModel>();
        body.Titles.Should().Equal(new TestTitleViewModel { MasterUserTitleId = 15001010002 }, new TestTitleViewModel
        {
            MasterUserTitleId = 15001010007,
        });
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

    private static TestCharacterViewModel StarterCharacter(string characterId, long masterCharacterId, int rarity, long masterWeaponId) =>
        new()
        {
            CharacterId = characterId,
            MasterCharacterId = masterCharacterId,
            Rarity = rarity,
            Exp = 0,
            Level = StarterRoster.StarterLevel,
            LimitBreakCount = 0,
            MasterWeaponId = masterWeaponId,
            MasterCostumeId = 0,
            MasterManaBoardPanelIds = [],
            MasterCharacterStrategyIds = [],
            MemoryGemId = string.Empty,
            EquipmentIds = [],
            StatusItems = [],
            IsLocked = false,
            RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        };

    private static TestPartyViewModel PartyWithAvatar(int partyId) =>
        new()
        {
            PartyId = partyId,
            Slots =
            [
                new TestPartySlotViewModel
                {
                    MainCharacterId = StarterRoster.AvatarCharacterId,
                    SubCharacterId = string.Empty,
                    MainScore = 0,
                    SubScore = 0,
                },
                new TestPartySlotViewModel { MainCharacterId = string.Empty, SubCharacterId = string.Empty, MainScore = 0, SubScore = 0 },
                new TestPartySlotViewModel { MainCharacterId = string.Empty, SubCharacterId = string.Empty, MainScore = 0, SubScore = 0 },
            ],
            MasterItemIds = [],
            MasterUserTitleId = 0,
            MasterUserTitleIdForEfficacy = 0,
            Score = 0,
        };

    #endregion
}
