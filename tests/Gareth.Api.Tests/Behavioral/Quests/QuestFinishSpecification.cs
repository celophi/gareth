using System.Text.Json.Nodes;
using Gareth.Api.Tests.TestModels.Protocol;
using Gareth.Api.Tests.TestModels.Quests;
using Gareth.Domain.Characters;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Behavioral.Quests;

public partial class QuestFinishSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 1101001;
    private const long EpisodeId = 1101;
    private const long ClearRewardGroupId = 500;
    private const long FirstClearRewardGroupId = 600;
    private const long LotteryEquipmentGroupId = 77;
    private const long CandyChestId = 261001;
    private const long GemChestId = 261002;
    private const long EmptyChestId = 261003;
    private const long TitleChestId = 261004;
    private const long GiftChestId = 261005;
    private const long GiftChestRewardGroupId = 706;
    private const long TitleChestRewardGroupId = 704;
    private const long CandyChestRewardGroupId = 701;
    private const long GemChestRewardGroupId = 702;
    private const long CandyId = 1010001;
    private const long CandyDropId = 2017002001;
    private const long CandyDropRewardGroupId = 703;
    private const long KnitwitDropId = 2017003001;
    private const long KnitwitDropRewardGroupId = 705;
    private const long KnitwitIconId = 600270001001;
    private const int MissionGroupId = 1010;
    private const long TimeRankId = 280002000001;
    private const long MissionRewardGroupId = 420012000001;
    private const long CompleteRewardGroupId = 420012000002;
    private const long CompleteMissionId = 280003101001;
    private const long RankSMissionId = 280003101002;
    private const long NoKnockOutMissionId = 280003101003;
    private const long OneKnockOutMissionId = 280003101004;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;

    private PlayerDataModel? _player = new()
    {
        Number = Defaults.AccountNumber,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    private QuestChapterMasterInfo _questChapter =
        new(ChapterId, EpisodeId, 10, 100, 50, 300, FirstClearRewardGroupId, ClearRewardGroupId, MissionGroupId, TimeRankId);

    private List<QuestMissionMasterInfo> _missions = [];

    private List<QuestRewardMasterInfo> _clearRewards =
    [
        new(5001, ClearRewardGroupId, RewardType.Item, 9001, 3),
    ];

    private readonly List<QuestRewardMasterInfo> _firstClearRewards =
    [
        new(6001, FirstClearRewardGroupId, RewardType.Gem, 0, 50),
    ];

    private readonly QuestRewardMasterInfo _lotteryEquipmentReward =
        new(7001, ClearRewardGroupId, RewardType.LotteryEquipment, LotteryEquipmentGroupId, 1);

    private List<LotteryEquipmentMasterInfo> _lotteryEquipments =
    [
        FixedReward(1, 8001, 30),
        FixedReward(2, 8002, 70),
    ];

    private readonly Dictionary<long, QuestRewardMasterInfo> _rewardsById = new()
    {
        [8001] = new(8001, 0, RewardType.Item, 9101, 1),
        [8002] = new(8002, 0, RewardType.Item, 9102, 2),
    };

    private int _roll;

    private readonly TestQuestFinishRequestViewModel _request = new()
    {
        MasterQuestChapterId = ChapterId,
        IsCleared = true,
        ClearTime = 4200,
        IsIgnoreExp = false,
        Hdr = Defaults.Hdr,
    };

    public QuestFinishSpecification(WebApplicationFactoryFixture webApplicationFactory)
    {
        var mocks = webApplicationFactory.MockSignedRequests();
        _gameDatabaseProviderMock = mocks.Database;

        _gameDatabaseProviderMock.MockPlayerStore(() => _player);

        _masterDataProviderMock = webApplicationFactory.Mock<IMasterDataProvider>();
        _masterDataProviderMock
            .Setup(a => a.GetCharacter(It.IsAny<long>()))
            .Returns((long masterCharacterId) => new CharacterMasterInfo(masterCharacterId, 1, 0));
        _masterDataProviderMock
            .Setup(a => a.CharacterLevelExpOf(It.IsAny<int>()))
            .Returns([0, 10, 25, 45, 70, 100]);
        _masterDataProviderMock
            .Setup(a => a.UserLevelExp)
            .Returns([0, 3, 6, 10]);
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns(() => _questChapter);
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                ClearRewardGroupId => _clearRewards,
                FirstClearRewardGroupId => _firstClearRewards,
                CandyChestRewardGroupId => [new(7101, CandyChestRewardGroupId, RewardType.Item, CandyId, 2)],
                GemChestRewardGroupId => [new(7102, GemChestRewardGroupId, RewardType.Gem, 0, 100)],
                CandyDropRewardGroupId => [new(7103, CandyDropRewardGroupId, RewardType.Item, CandyId, 1)],
                KnitwitDropRewardGroupId => [new(7105, KnitwitDropRewardGroupId, RewardType.Character, KnitwitIconId, 1)],
                TitleChestRewardGroupId => [new(7104, TitleChestRewardGroupId, RewardType.Title, 600210305001, 1)],
                GiftChestRewardGroupId => [new(7106, GiftChestRewardGroupId, RewardType.Gem, 0, 200, IsGift: true)],
                MissionRewardGroupId => [new(411200000101, MissionRewardGroupId, RewardType.Gem, 0, 10)],
                CompleteRewardGroupId => [new(411200000201, CompleteRewardGroupId, RewardType.Gem, 0, 30)],
                _ => [],
            });
        _masterDataProviderMock
            .Setup(a => a.QuestMissionsOf(It.IsAny<int>()))
            .Returns((int groupId) => groupId == MissionGroupId ? _missions : []);
        _masterDataProviderMock
            .Setup(a => a.FindQuestTimeRank(TimeRankId))
            .Returns(new QuestTimeRankMasterInfo(TimeRankId, 40, 60, 80));
        _masterDataProviderMock
            .Setup(a => a.TreasureChestsOf(ChapterId))
            .Returns(() =>
            [
                new(CandyChestId, CandyChestRewardGroupId),
                new(GemChestId, GemChestRewardGroupId),
                new(EmptyChestId, 0),
                new(TitleChestId, TitleChestRewardGroupId),
                new(GiftChestId, GiftChestRewardGroupId),
            ]);
        _masterDataProviderMock
            .Setup(a => a.FindQuestDrop(CandyDropId))
            .Returns(new QuestDropMasterInfo(CandyDropId, 2017002, 1, 10000, CandyDropRewardGroupId));
        _masterDataProviderMock
            .Setup(a => a.FindQuestDrop(KnitwitDropId))
            .Returns(new QuestDropMasterInfo(KnitwitDropId, 2017003, 1, 10000, KnitwitDropRewardGroupId));
        _masterDataProviderMock
            .Setup(a => a.LotteryEquipmentsOf(It.IsAny<long>()))
            .Returns(() => _lotteryEquipments);
        _masterDataProviderMock
            .Setup(a => a.FindReward(It.IsAny<long>()))
            .Returns((long rewardId) => _rewardsById.GetValueOrDefault(rewardId));

        _randomProviderMock = webApplicationFactory.Mock<IRandomProvider>();
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns(() => _roll);

        _httpClient = webApplicationFactory.CreateClient();
    }

    [Fact(DisplayName = "Quest finish should grant the experience, lucre, clear and first clear rewards when the chapter is cleared for the first time")]
    public async Task Test1()
    {
        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect a first clear with the chapter's rewards, and the rank at the top of the test's levels");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Should().BeEquivalentTo(new
        {
            Code = 0,
            IsFirstCleared = true,
            UserExp = 100,
            CharacterExp = 50,
            UnitExp = 50,
            Lucre = 300,
            ClearRewardIds = new[] { 5001L },
            QuestChapter = new TestQuestChapterViewModel
            {
                MasterQuestChapterId = ChapterId,
                MasterQuestEpisodeId = EpisodeId,
                ClearedMasterQuestMissionIds = [],
                MasterTreasureChestIds = [],
                PlayCount = 1,
                ClearCount = 1,
                ClearTime = 4200,
                ExpiredAt = 0,
            },
            UserStatus = ExpectedViewModels.StarterUserStatus() with { UserRank = new TestUserRankViewModel { Exp = 10, Level = 4 } },
        });

        Then("I expect the reward to list the clear item and the first clear gems");
        body.Reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = 9001, Quantity = 3 });
        body.Reward.Gems.Should().Equal(new TestGemViewModel { ChargeAmount = 0, FreeAmount = 50 });
        body.Reward.LotteryEquipmentRewards.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should grant only the clear rewards when the chapter was cleared before")]
    public async Task Test2()
    {
        Given("the player has cleared the chapter once");
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000 }],
        };

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect no first clear and no first clear gems");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.IsFirstCleared.Should().BeFalse();
        body.ClearRewardIds.Should().Equal(5001);
        body.Reward.Gems.Should().BeEmpty();
        body.QuestChapter.Should().BeEquivalentTo(
            new TestQuestChapterViewModel
            {
                MasterQuestChapterId = ChapterId,
                MasterQuestEpisodeId = EpisodeId,
                ClearedMasterQuestMissionIds = [],
                MasterTreasureChestIds = [],
                PlayCount = 2,
                ClearCount = 2,
                ClearTime = 4200,
                ExpiredAt = 0,
            });
    }

    [Fact(DisplayName = "Quest finish should grant nothing and count only the play when the chapter is not cleared")]
    public async Task Test3()
    {
        Given("the player loses the battle");
        _request.IsCleared = false;
        _request.ClearTime = 1000;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no experience, lucre or rewards, and a play without a clear");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Should().BeEquivalentTo(new
        {
            IsFirstCleared = false,
            UserExp = 0,
            UnitExp = 0,
            Lucre = 0,
            ClearRewardIds = Array.Empty<long>(),
            QuestChapter = new TestQuestChapterViewModel
            {
                MasterQuestChapterId = ChapterId,
                MasterQuestEpisodeId = EpisodeId,
                ClearedMasterQuestMissionIds = [],
                MasterTreasureChestIds = [],
                PlayCount = 1,
                ClearCount = 0,
                ClearTime = 0,
                ExpiredAt = 0,
            },
        });
        body.Reward.Items.Should().BeEmpty();
        body.Reward.Gems.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should treat a request without a clear flag as not cleared")]
    public async Task Test4()
    {
        Given("the client sends no clear flag or clear time");
        _request.IsCleared = null;
        _request.ClearTime = null;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect a play without a clear");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.IsFirstCleared.Should().BeFalse();
        body.QuestChapter.Should().BeEquivalentTo(
            new TestQuestChapterViewModel
            {
                MasterQuestChapterId = ChapterId,
                MasterQuestEpisodeId = EpisodeId,
                ClearedMasterQuestMissionIds = [],
                MasterTreasureChestIds = [],
                PlayCount = 1,
                ClearCount = 0,
                ClearTime = 0,
                ExpiredAt = 0,
            });
    }

    [Theory(DisplayName = "Quest finish should keep the best clear time when ")]
    [InlineData("the new clear is slower", 6000, 5000)]
    [InlineData("the new clear is faster", 3000, 3000)]
    public async Task Test5(string _, int clearTime, int expectedClearTime)
    {
        Given("the player has cleared the chapter in 5000");
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000 }],
        };
        _request.ClearTime = clearTime;

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the best of the two clear times");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.QuestChapter.ClearTime.Should().Be(expectedClearTime);
    }

    [Fact(DisplayName = "Quest finish should save the chapter's new play count, clear count and clear time")]
    public async Task Test6()
    {
        When("I finish the quest with a clear");
        await FinishQuestAsync();

        Then("I expect the player to have been saved with the chapter record");
        var expected = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 4200 }],
        };
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(ItShould.Be(
                expected,
                options => options.Including(player => player.Number).Including(player => player.QuestChapters))),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should return six party characters, main and sub of each slot, since the result screen indexes all six")]
    public async Task Test7()
    {
        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the starter party, the avatar alone and grown by the quest's 50 exp, as six entries with blanks for the empty places");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        TestQuestPartyCharacterViewModel blank = new TestQuestPartyCharacterViewModel
        {
            CharacterId = string.Empty,
            MasterCharacterId = 0,
            Exp = 0,
            Rarity = 0,
            Level = 0,
            IsSupport = false,
            IsLinkLevelUp = false,
        };
        body.PartyCharacters.Should().Equal(
            new TestQuestPartyCharacterViewModel
            {
                CharacterId = StarterRoster.AvatarCharacterId,
                MasterCharacterId = 600211101001,
                Exp = 50,
                Rarity = 1,
                Level = 4,
                IsSupport = false,
                IsLinkLevelUp = false,
            },
            blank,
            blank,
            blank,
            blank,
            blank);
    }

    [Fact(DisplayName = "Quest finish should return the selected party's characters, including subs")]
    public async Task Test8()
    {
        Given("the player selected a party of the companion with the avatar as its sub");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000001" }] },
                new PartyDataModel
                {
                    PartyId = 2,
                    Slots = [new PartySlotDataModel { MainCharacterId = "c00000002", SubCharacterId = "c00000001" }],
                },
            ],
            SelectedPartyId = 2,
        };

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the companion, then the avatar, then four blanks");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.PartyCharacters.Select(character => character.CharacterId).Should()
            .Equal("c00000002", "c00000001", string.Empty, string.Empty, string.Empty, string.Empty);
    }

    [Theory(DisplayName = "Quest finish should roll one fixed reward per lottery equipment group, weighted by rate, when the roll is ")]
    [InlineData("inside the first row's rate", 29, 8001L, 9101L, 1)]
    [InlineData("past the first row's rate", 30, 8002L, 9102L, 2)]
    public async Task Test9(string _, int roll, long expectedRewardId, long expectedItemId, int expectedQuantity)
    {
        Given("the clear rewards include a lottery equipment reward");
        _clearRewards = [.. _clearRewards, _lotteryEquipmentReward];
        _roll = roll;

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward to name the rolled reward and no equipment");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.LotteryEquipmentRewards.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [expectedRewardId], UserEquipmentIds = [] });

        Then("I expect the rolled reward's item to be granted with the clear item");
        body.Reward.Items.Should().Equal(
            new TestItemViewModel { MasterItemId = 9001, Quantity = 3 },
            new TestItemViewModel { MasterItemId = expectedItemId, Quantity = expectedQuantity });

        Then("I expect the roll to have been drawn over the fixed rows' total rate");
        _randomProviderMock.Verify(a => a.NextInt(100), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should roll the last fixed reward of a group whose rates sum to zero")]
    public async Task Test15()
    {
        Given("the lottery equipment group's fixed rows have no rate");
        _clearRewards = [_lotteryEquipmentReward];
        _lotteryEquipments =
        [
            FixedReward(1, 8001, 0),
            FixedReward(2, 8002, 0),
        ];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the last row's reward, rolled over a total of one");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.LotteryEquipmentRewards.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [8002], UserEquipmentIds = [] });
        _randomProviderMock.Verify(a => a.NextInt(1), Times.Once());
    }

    [Fact(DisplayName = "Quest finish should return the first party's characters when the selected party no longer exists")]
    public async Task Test10()
    {
        Given("the player selected party five but only stored party one");
        _player = _player! with
        {
            Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000002" }] }],
            SelectedPartyId = 5,
        };

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect party one's characters");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.PartyCharacters.Select(character => character.CharacterId).Should()
            .Equal("c00000002", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
    }

    [Fact(DisplayName = "Quest finish should skip a rolled reward that is missing from the master data")]
    public async Task Test11()
    {
        Given("the rolled reward has no MasterReward row");
        _clearRewards = [_lotteryEquipmentReward];
        _rewardsById.Clear();

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward with no rolled rewards");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.LotteryEquipmentRewards.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new TestLotteryEquipmentRewardViewModel { MasterRewardId = 7001, MasterRewardIds = [], UserEquipmentIds = [] });
    }

    [Fact(DisplayName = "Quest finish should never list a lottery equipment reward among its own rolled rewards, since the client would recurse forever")]
    public async Task Test12()
    {
        Given("the clear rewards include a lottery equipment reward");
        _clearRewards = [_lotteryEquipmentReward];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the rolled rewards not to contain the lottery equipment reward");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.LotteryEquipmentRewards.Single().MasterRewardIds.Should().NotContain(7001);
    }

    [Fact(DisplayName = "Quest finish should answer every collection as an array and no field as null except the ranking score and abyss, which a normal quest's result screen accepts as null")]
    public async Task Test13()
    {
        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no null in the response but the ranking score and the abyss");
        await response.ShouldContainNoNullsAsync("$.ranking.rankingScore", "$.abyss.abyss");

    }

    [Fact(DisplayName = "Quest finish should return bad request when no player has the user id")]
    public async Task Test14()
    {
        Given("no player has the user id");
        _player = default;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the response to be the following error");
        await response.ShouldBeTheFollowingServiceExceptionBadRequestAsync(
            "PlayerNotFound",
            "No player has the supplied user id. A device enrolls its player with client/id first.");
    }

    [Fact(DisplayName = "Quest finish should save the items and lucre and return the player's new totals when the player already has some")]
    public async Task Test17()
    {
        Given("a chapter that also gives two of a point, and a player with items and lucre");
        _clearRewards = [.. _clearRewards, new(5002, ClearRewardGroupId, RewardType.Point, 401010009, 2)];
        _player = _player! with
        {
            Items = [new() { MasterId = 9001, Quantity = 4 }, new() { MasterId = 9002, Quantity = 1 }],
            Points = [new() { MasterId = 401010001, Quantity = 700 }],
        };

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the totals of what changed, beside the 300 lucre the quest gave");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Lucre.Should().Be(300);
        body.Reward.Items.Should().Equal(new TestItemViewModel { MasterItemId = 9001, Quantity = 7 });
        body.Reward.Points.Should().Equal(
            new TestPointViewModel { MasterPointId = 401010009, Quantity = 2 },
            new TestPointViewModel { MasterPointId = 401010001, Quantity = 1000 });

        Then("I expect the player to have been saved once, with everything");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.Select(item => item.Quantity).SequenceEqual(new[] { 7, 1 })
                && player.Points.Select(point => point.Quantity).SequenceEqual(new[] { 1000, 2 }))),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should leave the items and lucre alone when the quest is not cleared")]
    public async Task Test16()
    {
        Given("a player with lucre who loses");
        _player = _player! with { Points = [new() { MasterId = 401010001, Quantity = 700 }] };
        _request.IsCleared = false;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no totals, and the lucre kept");
        var body = await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>();
        body.Reward.Items.Should().BeEmpty();
        body.Reward.Points.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Count == 0 && player.Points.Single().Quantity == 700)),
            Times.Once());
    }

    [Theory(DisplayName = "Quest finish should give a character that a first clear rewards ")]
    [InlineData("to the player, and send it with the weapons, when there is room", 400, true)]
    [InlineData("as a gift when the player has no room", 1, false)]
    public async Task Test55(string _, long characterLimit, bool kept)
    {
        Given("a chapter whose first clear rewards a character, and a player with or without room");
        _firstClearRewards.Add(new(6002, FirstClearRewardGroupId, RewardType.Character, 600210509001, 1));
        _masterDataProviderMock.Setup(a => a.DefineValueOf("CHARACTER_MAX_POSSESSION_COUNT_DEFAULT")).Returns(characterLimit);

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the character kept and sent, or held as a gift");
        response.ShouldBeOk();
        var reward = (await response.ReadGameContentAsAsync<TestQuestFinishResponseViewModel>()).Reward;
        var saved = Saved();
        if (kept)
        {
            saved.Characters.Should().Contain(character => character.MasterCharacterId == 600210509001);
            reward.Characters
                .Should().Contain(character => character.MasterCharacterId == 600210509001);
            reward.Weapons.Count.Should().BeGreaterThan(0);
            saved.Gifts.Should().BeEmpty();
        }
        else
        {
            saved.Characters.Should().NotContain(character => character.MasterCharacterId == 600210509001);
            saved.Gifts.Should().ContainSingle().Which.Should().Match<GiftDataModel>(gift =>
                gift.RewardType == (int)RewardType.Character && gift.ItemId == 600210509001);
            reward.Gifts.Should().HaveCount(1);
        }
    }

    #region Helpers

    private void UseStoryMissions() =>
        _missions =
        [
            new(CompleteMissionId, 16, 0, CompleteRewardGroupId),
            new(RankSMissionId, 1, 4, MissionRewardGroupId),
            new(NoKnockOutMissionId, 4, 0, MissionRewardGroupId),
            new(OneKnockOutMissionId, 4, 1, MissionRewardGroupId),
        ];

    private static JsonNode SkillLog(int count) =>
        new JsonObject { ["skillId"] = 1, ["count"] = count };

    private static JsonNode CharacterLog(int deadCount) =>
        new JsonObject { ["characterId"] = "c00000001", ["deadCount"] = deadCount, ["damage"] = 120 };

    private static LotteryEquipmentMasterInfo FixedReward(long id, long masterRewardId, int rate) =>
        new(id, 1, LotteryEquipmentMasterInfo.FixedRewardType, 0, 0, EquipmentTypes.None, masterRewardId, rate);

    private PlayerDataModel Saved() =>
        _gameDatabaseProviderMock.Invocations.Last(invocation => invocation.Method.Name == nameof(IGameDatabaseProvider.UpdatePlayerAsync)).Arguments[0] as PlayerDataModel
            ?? throw new InvalidOperationException("No player was saved.");

    private Task<HttpResponseMessage> FinishQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/finish", _request, Defaults.PlayerId);

    #endregion
}
