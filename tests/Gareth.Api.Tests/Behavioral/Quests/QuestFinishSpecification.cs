using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;
using Gareth.Infrastructure.Providers.Signing;

namespace Gareth.Api.Tests.Behavioral.Quests;

public class QuestFinishSpecification : IClassFixture<WebApplicationFactoryFixture>
{
    private const long ChapterId = 1101001;
    private const long EpisodeId = 1101;
    private const long ClearRewardGroupId = 500;
    private const long FirstClearRewardGroupId = 600;
    private const long LotteryEquipmentGroupId = 77;
    private const long CandyChestId = 261001;
    private const long GemChestId = 261002;
    private const long EmptyChestId = 261003;
    private const long CharacterChestId = 261004;
    private const long CharacterChestRewardGroupId = 704;
    private const int CharacterRewardType = 3;
    private const long CandyChestRewardGroupId = 701;
    private const long GemChestRewardGroupId = 702;
    private const long CandyId = 1010001;
    private const long CandyDropId = 2017002001;
    private const long CandyDropRewardGroupId = 703;
    private const int GemRewardType = 1;
    private const int ItemRewardType = 2;
    private const int MissionGroupId = 1010;
    private const long TimeRankId = 280002000001;
    private const long MissionRewardGroupId = 420012000001;
    private const long CompleteRewardGroupId = 420012000002;
    private const long CompleteMissionId = 280003101001;
    private const long RankSMissionId = 280003101002;
    private const long NoKnockOutMissionId = 280003101003;
    private const long OneKnockOutMissionId = 280003101004;
    private const long AbyssId = 900100000002;
    private const long AbyssRewardId = 350004101001;
    private const long TowerRewardId = 360004000101;
    private const long FloorRewardGroupId = 420035002001;
    private const long SkeinId = 401030101;
    private const long SpellShardId = 401030001;

    private readonly HttpClient _httpClient;

    private readonly Mock<IGameDatabaseProvider> _gameDatabaseProviderMock;
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock;
    private readonly Mock<IRandomProvider> _randomProviderMock;
    private readonly Mock<IResponseSigningProvider> _responseSigningProviderMock;
    private readonly Mock<TimeProvider> _timeProviderMock;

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
        new(5001, ClearRewardGroupId, ItemRewardType, 9001, 3),
    ];

    private readonly List<QuestRewardMasterInfo> _firstClearRewards =
    [
        new(6001, FirstClearRewardGroupId, GemRewardType, 0, 50),
    ];

    private readonly QuestRewardMasterInfo _lotteryEquipmentReward =
        new(7001, ClearRewardGroupId, QuestRewardMasterInfo.LotteryEquipmentRewardType, LotteryEquipmentGroupId, 1);

    private List<LotteryEquipmentMasterInfo> _lotteryEquipments =
    [
        FixedReward(1, 8001, 30),
        FixedReward(2, 8002, 70),
    ];

    private readonly Dictionary<long, QuestRewardMasterInfo> _rewardsById = new()
    {
        [8001] = new(8001, 0, ItemRewardType, 9101, 1),
        [8002] = new(8002, 0, ItemRewardType, 9102, 2),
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
        _gameDatabaseProviderMock = webApplicationFactory.Mock<IGameDatabaseProvider>();
        _gameDatabaseProviderMock
            .Setup(a => a.GetAccountByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => TestDevice.Account);

        _gameDatabaseProviderMock
            .Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync(() => _player);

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
                CandyChestRewardGroupId => [new(7101, CandyChestRewardGroupId, ItemRewardType, CandyId, 2)],
                GemChestRewardGroupId => [new(7102, GemChestRewardGroupId, GemRewardType, 0, 100)],
                CandyDropRewardGroupId => [new(7103, CandyDropRewardGroupId, ItemRewardType, CandyId, 1)],
                CharacterChestRewardGroupId => [new(7104, CharacterChestRewardGroupId, CharacterRewardType, 600210305001, 1)],
                MissionRewardGroupId => [new(411200000101, MissionRewardGroupId, GemRewardType, 0, 10)],
                CompleteRewardGroupId => [new(411200000201, CompleteRewardGroupId, GemRewardType, 0, 30)],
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
                new(CharacterChestId, CharacterChestRewardGroupId),
            ]);
        _masterDataProviderMock
            .Setup(a => a.FindQuestDrop(CandyDropId))
            .Returns(new QuestDropMasterInfo(CandyDropId, 2017002, 1, 10000, CandyDropRewardGroupId));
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

    [Fact(DisplayName = "Quest finish should grant the experience, lucre, clear and first clear rewards when the chapter is cleared for the first time")]
    public async Task Test1()
    {
        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect a first clear with the chapter's rewards, and the rank at the top of the test's levels");
        response.ShouldBeOk();
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Should().BeEquivalentTo(new
        {
            Code = 0,
            IsFirstCleared = true,
            UserExp = 100,
            CharacterExp = 50,
            UnitExp = 50,
            Lucre = 300,
            ClearRewardIds = new[] { 5001L },
            QuestChapter = new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 1, 1, 4200, 0),
            UserStatus = ExpectedViewModels.StarterUserStatus() with { UserRank = new UserRankViewModel(10, 4) },
        });

        Then("I expect the reward to list the clear item and the first clear gems");
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":9001,"quantity":3}""");
        RawTextsOf(body.Reward.Gems).Should().Equal("""{"chargeAmount":0,"freeAmount":50}""");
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.IsFirstCleared.Should().BeFalse();
        body.ClearRewardIds.Should().Equal(5001);
        body.Reward.Gems.Should().BeEmpty();
        body.QuestChapter.Should().BeEquivalentTo(
            new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 2, 2, 4200, 0));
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Should().BeEquivalentTo(new
        {
            IsFirstCleared = false,
            UserExp = 0,
            UnitExp = 0,
            Lucre = 0,
            ClearRewardIds = Array.Empty<long>(),
            QuestChapter = new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 1, 0, 0, 0),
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.IsFirstCleared.Should().BeFalse();
        body.QuestChapter.Should().BeEquivalentTo(
            new QuestChapterStructViewModel(ChapterId, EpisodeId, [], [], 1, 0, 0, 0));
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        var blank = new QuestPartyCharacterStructViewModel(string.Empty, 0, 0, 0, 0, false, false);
        body.PartyCharacters.Should().Equal(
            new QuestPartyCharacterStructViewModel(StarterRoster.AvatarCharacterId, 600211101001, 50, 1, 4, false, false),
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.PartyCharacters.Select(character => character.CharacterId).Should()
            .Equal("c00000002", "c00000001", string.Empty, string.Empty, string.Empty, string.Empty);
    }

    [Theory(DisplayName = "Quest finish should roll one fixed reward per lottery equipment group, weighted by rate, when the roll is ")]
    [InlineData("inside the first row's rate", 29, 8001L, """{"masterItemId":9101,"quantity":1}""")]
    [InlineData("past the first row's rate", 30, 8002L, """{"masterItemId":9102,"quantity":2}""")]
    public async Task Test9(string _, int roll, long expectedRewardId, string expectedItem)
    {
        Given("the clear rewards include a lottery equipment reward");
        _clearRewards = [.. _clearRewards, _lotteryEquipmentReward];
        _roll = roll;

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the lottery equipment reward to name the rolled reward and no equipment");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            $$"""{"masterRewardId":7001,"masterRewardIds":[{{expectedRewardId}}],"userEquipmentIds":[]}""");

        Then("I expect the rolled reward's item to be granted with the clear item");
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":9001,"quantity":3}""", expectedItem);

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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            """{"masterRewardId":7001,"masterRewardIds":[8002],"userEquipmentIds":[]}""");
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.LotteryEquipmentRewards).Should().Equal(
            """{"masterRewardId":7001,"masterRewardIds":[],"userEquipmentIds":[]}""");
    }

    [Fact(DisplayName = "Quest finish should never list a lottery equipment reward among its own rolled rewards, since the client would recurse forever")]
    public async Task Test12()
    {
        Given("the clear rewards include a lottery equipment reward");
        _clearRewards = [_lotteryEquipmentReward];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the rolled rewards not to contain the lottery equipment reward");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.LotteryEquipmentRewards.Single().GetProperty("masterRewardIds").EnumerateArray()
            .Select(id => id.GetInt64()).Should().NotContain(7001);
    }

    [Fact(DisplayName = "Quest finish should answer every collection as an array and no field as null except the ranking score and abyss, which a normal quest's result screen accepts as null")]
    public async Task Test13()
    {
        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no null in the response but the ranking score and the abyss");
        var body = await response.ReadGameJsonAsync();
        body.ShouldContainNoNulls("$.ranking.rankingScore", "$.abyss.abyss");

        Then("I expect the collections the result screen reads to be arrays");
        foreach (var field in new[] { "clearQuestMissionIds", "clearRewardIds", "dropRewardIds", "towerClearRewardIds", "abyssClearRewardIds", "partyCharacters", "missions", "tickets" })
        {
            body.GetProperty(field).ValueKind.Should().Be(JsonValueKind.Array, field);
        }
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
        _clearRewards = [.. _clearRewards, new(5002, ClearRewardGroupId, QuestRewardMasterInfo.PointRewardType, 401010009, 2)];
        _player = _player! with
        {
            Items = [new() { MasterId = 9001, Quantity = 4 }, new() { MasterId = 9002, Quantity = 1 }],
            Points = [new() { MasterId = 401010001, Quantity = 700 }],
        };

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the totals of what changed, beside the 300 lucre the quest gave");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Lucre.Should().Be(300);
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":9001,"quantity":7}""");
        RawTextsOf(body.Reward.Points).Should().Equal(
            """{"masterPointId":401010009,"quantity":2}""", """{"masterPointId":401010001,"quantity":1000}""");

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
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Items.Should().BeEmpty();
        body.Reward.Points.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Count == 0 && player.Points.Single().Quantity == 700)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give the content of a treasure chest and remember it as opened when the player opens it for the first time")]
    public async Task Test18()
    {
        Given("the player opened the chest with candy");
        _request.MasterTreasureChestIds = [CandyChestId];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the candy beside the clear item, and the chest as opened");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.Items).Should().Equal(
            """{"masterItemId":9001,"quantity":3}""", """{"masterItemId":1010001,"quantity":2}""");
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(CandyChestId);

        Then("I expect both to have been saved");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.Single(item => item.MasterId == CandyId).Quantity == 2
                && player.QuestChapters.Single().TreasureChestIds.Single() == CandyChestId)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should add the gems of a first clear and a treasure chest to the player's gems and send the new balance")]
    public async Task Test27()
    {
        Given("a player with 1000 gems who opens the chest with 100 gems on a first clear worth 50");
        _player = _player! with { Gems = 1000 };
        _request.MasterTreasureChestIds = [GemChestId];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect one entry with the new balance, as the client sets its gems to it");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.Gems).Should().Equal("""{"chargeAmount":0,"freeAmount":1150}""");
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(GemChestId);

        Then("I expect the player saved with 1150 gems");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Gems == 1150)),
            Times.Once());
    }

    [Theory(DisplayName = "Quest finish should give nothing for a treasure chest when ")]
    [InlineData("it was opened in an earlier play", CandyChestId, true, true)]
    [InlineData("the quest is not cleared", CandyChestId, false, false)]
    [InlineData("its content is something the server does not keep yet", CharacterChestId, true, false)]
    [InlineData("it has no content", EmptyChestId, true, false)]
    [InlineData("it belongs to another quest", 269999L, true, false)]
    public async Task Test19(string _, long chestId, bool isCleared, bool isOpenedBefore)
    {
        Given("the player opened the chest, maybe not for the first time");
        List<long> openedBefore = isOpenedBefore ? [chestId] : [];
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000, TreasureChestIds = openedBefore }],
        };
        _request.IsCleared = isCleared;
        _request.MasterTreasureChestIds = [chestId];
        _clearRewards = [];

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect no reward, and the same opened chests as before");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Items.Should().BeEmpty();
        body.Reward.Gems.Should().BeEmpty();
        body.QuestChapter.MasterTreasureChestIds.Should().Equal(openedBefore);
    }

    [Theory(DisplayName = "Quest finish should take away the battle items the player used, also when the quest is lost, when the player has ")]
    [InlineData("more than was used", 5, true, 3)]
    [InlineData("less than was used", 1, true, 0)]
    [InlineData("more than was used and loses", 5, false, 3)]
    public async Task Test20(string _, int owned, bool isCleared, int expected)
    {
        Given("the player used two candies");
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = owned }] };
        _request.ConsumeBattleItems = [new(CandyId, 2)];
        _request.IsCleared = isCleared;
        _clearRewards = [];

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect the new total of the candy, saved too");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.Items).Should().Equal($$"""{"masterItemId":1010001,"quantity":{{expected}}}""");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Sum(item => item.Quantity) == expected)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should return one total for an item when the player used some and received some")]
    public async Task Test21()
    {
        Given("the player used one of five candies and found two in a chest");
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = 5 }] };
        _request.ConsumeBattleItems = [new(CandyId, 1)];
        _request.MasterTreasureChestIds = [CandyChestId];
        _clearRewards = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect six candies");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":1010001,"quantity":6}""");
    }

    [Theory(DisplayName = "Quest finish should make sure the player has a candy for the battle item tutorial of 1-7, where the game waits until one is picked, when the player ")]
    [InlineData("clears 1-6 without one", 210010001106, true, 0, 1)]
    [InlineData("clears 1-6 with some", 210010001106, true, 3, 3)]
    [InlineData("does not clear 1-6", 210010001106, false, 0, 0)]
    [InlineData("loses 1-7 after using the last one", 210010001107, false, 0, 1)]
    [InlineData("clears 1-7", 210010001107, true, 0, 0)]
    [InlineData("clears an earlier quest", 210010001104, true, 0, 0)]
    public async Task Test22(string _, long chapterId, bool isCleared, int owned, int expected)
    {
        Given("a player who finishes the quest");
        _clearRewards = [];
        _request.MasterQuestChapterId = chapterId;
        _request.IsCleared = isCleared;
        _player = _player! with
        {
            Items = [new() { MasterId = CandyId, Quantity = owned }],
            QuestChapters = chapterId == 210010001107
                ? [new QuestChapterDataModel { MasterQuestChapterId = 210010001106, PlayCount = 1, ClearCount = 1 }]
                : [],
        };

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect this many candies to be saved, and the response to name them only when they changed");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        RawTextsOf(body.Reward.Items).Should().Equal(
            expected == owned ? [] : [$$"""{"masterItemId":1010001,"quantity":{{expected}}}"""]);
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Sum(item => item.Quantity) == expected)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should change nothing when the player took a battle item along but did not use it")]
    public async Task Test23()
    {
        Given("the client reports the candy with a quantity of zero, as it does for an unused item");
        _player = _player! with { Items = [new() { MasterId = CandyId, Quantity = 1 }] };
        _request.ConsumeBattleItems = [new(CandyId, 0)];
        _clearRewards = [];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect no new totals, and the candy kept");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.Reward.Items.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player => player.Items.Single().Quantity == 1)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should pay the drops rolled at the start once for each defeat, list them, and end the battle in progress")]
    public async Task Test24()
    {
        Given("the battle in progress has a candy drop for enemy 5, and the client reports enemy 5 defeated twice, without the drops, as it does");
        _player = _player! with
        {
            QuestBattle = new()
            {
                MasterQuestChapterId = ChapterId,
                Enemies = [new() { EnemyId = 5, MasterQuestDropIds = [CandyDropId] }],
            },
        };
        _request.Enemies =
        [
            JsonNode.Parse("""{"enemyId":5,"masterEnemyId":1201001,"masterQuestDropGroupId":2017002,"masterQuestDropIds":null,"damage":120,"isRandom":false,"appearCount":2,"defeatCount":2}"""),
            JsonNode.Parse("""{"enemyId":6,"defeatCount":1}"""),
            null,
        ];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the drop listed twice, and two candies beside the clear item");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.DropRewardIds.Should().Equal(CandyDropId, CandyDropId);
        RawTextsOf(body.Reward.Items).Should().Equal(
            """{"masterItemId":9001,"quantity":3}""", """{"masterItemId":1010001,"quantity":2}""");

        Then("I expect the candies saved, the battle in progress gone, and the paid drops remembered");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.Single(item => item.MasterId == CandyId).Quantity == 2
                && player.QuestBattle == null
                && player.LastPaidQuestDrops!.MasterQuestChapterId == ChapterId
                && player.LastPaidQuestDrops.MasterQuestDropIds.SequenceEqual(new[] { CandyDropId, CandyDropId }))),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should list the drops of the last finish again, without paying them, when the game sends the same finish again after a lost connection")]
    public async Task Test26()
    {
        Given("no battle in progress, and the last finish of this quest paid two candy drops");
        _player = _player! with
        {
            LastPaidQuestDrops = new() { MasterQuestChapterId = ChapterId, MasterQuestDropIds = [CandyDropId, CandyDropId] },
        };
        _request.Enemies = [JsonNode.Parse("""{"enemyId":5,"defeatCount":2}""")];

        When("I finish the quest with a clear");
        var response = await FinishQuestAsync();

        Then("I expect the two drops listed, no candy paid, and the drops still remembered");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.DropRewardIds.Should().Equal(CandyDropId, CandyDropId);
        RawTextsOf(body.Reward.Items).Should().Equal("""{"masterItemId":9001,"quantity":3}""");
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.All(item => item.MasterId != CandyId)
                && player.LastPaidQuestDrops!.MasterQuestDropIds.Count == 2)),
            Times.Once());
    }

    [Theory(DisplayName = "Quest finish should list no drops when ")]
    [InlineData("no battle is in progress and no finish was remembered", false, true)]
    [InlineData("the battle is lost", true, false)]
    public async Task Test25(string _, bool battleInProgress, bool isCleared)
    {
        Given("the battle in progress, if any, has a candy drop for enemy 5, and the client reports enemy 5 defeated");
        _player = _player! with
        {
            QuestBattle = battleInProgress
                ? new() { MasterQuestChapterId = ChapterId, Enemies = [new() { EnemyId = 5, MasterQuestDropIds = [CandyDropId] }] }
                : null,
        };
        _request.Enemies = [JsonNode.Parse("""{"enemyId":5,"defeatCount":1}""")];
        _request.IsCleared = isCleared;

        When("I finish the quest");
        var response = await FinishQuestAsync();

        Then("I expect an empty drop list and no candy");
        var body = await response.ReadGameContentAsAsync<QuestFinishResponse>();
        body.DropRewardIds.Should().BeEmpty();
        _gameDatabaseProviderMock.Verify(
            a => a.UpdatePlayerAsync(It.Is<PlayerDataModel>(player =>
                player.Items.All(item => item.MasterId != CandyId) && player.QuestBattle == null)),
            Times.Once());
    }

    [Fact(DisplayName = "Quest finish should give the unit exp to every character of the party, level them up and send them in the reward")]
    public async Task Test28()
    {
        Given("a party of the three starters");
        _player = _player! with
        {
            Parties =
            [
                new PartyDataModel
                {
                    PartyId = 1,
                    Slots =
                    [
                        new PartySlotDataModel { MainCharacterId = "c00000001", SubCharacterId = "c00000002" },
                        new PartySlotDataModel { MainCharacterId = "c00000000" },
                    ],
                },
            ],
        };

        When("I clear the quest worth 50 unit exp");
        var response = await FinishQuestAsync();

        Then("I expect each starter at level 4 with 50 exp, in the reward and among the party characters");
        var body = await response.ReadGameJsonAsync();
        var characters = body.GetProperty("reward").GetProperty("characters").EnumerateArray().ToList();
        characters.Select(character => character.GetProperty("characterId").GetString()).Should().BeEquivalentTo("c00000000", "c00000001", "c00000002");
        characters.Should().OnlyContain(character => character.GetProperty("level").GetInt32() == 4 && character.GetProperty("exp").GetInt32() == 50);
        body.GetProperty("partyCharacters").EnumerateArray()
            .Where(character => character.GetProperty("characterId").GetString() != string.Empty)
            .Should().OnlyContain(character => character.GetProperty("level").GetInt32() == 4);

        Then("I expect the starters' growth saved");
        Saved().StarterCharacters.Should().HaveCount(3).And.OnlyContain(starter => starter.Level == 4 && starter.Exp == 50);
    }

    [Fact(DisplayName = "Quest finish should give no exp, and send the party unchanged, when the game asks it to ignore exp")]
    public async Task Test29()
    {
        Given("a finish that ignores exp");
        _request.IsIgnoreExp = true;

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect no unit exp, and the party sent unchanged so the results screen shows its levels");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("unitExp").GetInt32().Should().Be(0);
        var character = body.GetProperty("reward").GetProperty("characters").EnumerateArray().Single();
        character.GetProperty("level").GetInt32().Should().Be(1);
        character.GetProperty("exp").GetInt32().Should().Be(0);
        Saved().StarterCharacters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should stop a character's exp at its rarity's level cap")]
    public async Task Test30()
    {
        Given("a level cap of 3 for one-star characters");
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("character.max_level_rarity_1"))
            .Returns(3);

        When("I clear the quest worth 50 unit exp");
        await FinishQuestAsync();

        Then("I expect the one-star avatar at level 3 with the 25 exp that level needs");
        Saved().StarterCharacters.Single(starter => starter.CharacterId == "c00000001")
            .Should().Match<CharacterDataModel>(starter => starter.Level == 3 && starter.Exp == 25);
    }

    [Fact(DisplayName = "Quest finish should grow a drawn character in the party and keep its growth on the character")]
    public async Task Test31()
    {
        Given("a party led by a drawn character with 40 exp at level 3");
        _player = _player! with
        {
            Characters = [new CharacterDataModel { CharacterId = "c00000003", MasterCharacterId = 600200001001, Rarity = 4, Level = 3, Exp = 40 }],
            Parties = [new PartyDataModel { PartyId = 1, Slots = [new PartySlotDataModel { MainCharacterId = "c00000003" }] }],
        };

        When("I clear the quest worth 50 unit exp");
        await FinishQuestAsync();

        Then("I expect the character at level 5 with 90 exp, and no starter grown");
        Saved().Characters.Single().Should().Match<CharacterDataModel>(character => character.Level == 5 && character.Exp == 90);
        Saved().StarterCharacters.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should add the user exp to the player's rank and save it")]
    public async Task Test32()
    {
        Given("a player at rank 2 with 3 exp, and a level 5 that needs 200");
        _player = _player! with { RankExp = 3, RankLevel = 2 };
        _masterDataProviderMock.Setup(a => a.UserLevelExp).Returns([0, 3, 6, 10, 200]);

        When("I clear the quest worth 100 user exp");
        var response = await FinishQuestAsync();

        Then("I expect rank 4 with 103 exp, sent and saved");
        var body = await response.ReadGameJsonAsync();
        var rank = body.GetProperty("userStatus").GetProperty("userRank");
        rank.GetProperty("exp").GetInt64().Should().Be(103);
        rank.GetProperty("level").GetInt32().Should().Be(4);
        Saved().Should().Match<PlayerDataModel>(player => player.RankExp == 103 && player.RankLevel == 4);
    }

    [Fact(DisplayName = "Quest finish should keep the rank when the quest is lost")]
    public async Task Test33()
    {
        Given("a player at rank 2 with 3 exp");
        _player = _player! with { RankExp = 3, RankLevel = 2 };
        _request.IsCleared = false;

        When("I lose the quest");
        var response = await FinishQuestAsync();

        Then("I expect rank 2 with 3 exp");
        var rank = (await response.ReadGameJsonAsync()).GetProperty("userStatus").GetProperty("userRank");
        rank.GetProperty("exp").GetInt64().Should().Be(3);
        rank.GetProperty("level").GetInt32().Should().Be(2);
    }

    [Fact(DisplayName = "Quest finish should achieve every mission of a fast clear with no knock-outs, the complete mission too, and pay their gems")]
    public async Task Test34()
    {
        Given("the chapter's S rank, no knock-out and one knock-out missions, and a player with 1000 gems");
        UseStoryMissions();
        _player = _player! with { Gems = 1000 };
        _request.ClearTime = 40;
        _request.Characters = [CharacterLog(0), CharacterLog(0)];

        When("I clear the quest in 40 seconds with no knock-outs");
        var response = await FinishQuestAsync();

        Then("I expect all four missions sent as new and in the chapter");
        var body = await response.ReadGameJsonAsync();
        IdsOf(body.GetProperty("clearQuestMissionIds"))
            .Should().Equal(CompleteMissionId, RankSMissionId, NoKnockOutMissionId, OneKnockOutMissionId);
        IdsOf(body.GetProperty("questChapter").GetProperty("clearedMasterQuestMissionIds"))
            .Should().BeEquivalentTo([CompleteMissionId, RankSMissionId, NoKnockOutMissionId, OneKnockOutMissionId]);

        Then("I expect 50 first clear gems, 3 x 10 and 30 more, saved with the missions");
        Saved().Gems.Should().Be(1110);
        Saved().QuestChapters.Single().ClearedMissionIds
            .Should().BeEquivalentTo([CompleteMissionId, RankSMissionId, NoKnockOutMissionId, OneKnockOutMissionId]);
    }

    [Fact(DisplayName = "Quest finish should achieve only the missions a slow clear with one knock-out meets")]
    public async Task Test35()
    {
        Given("the chapter's S rank, no knock-out and one knock-out missions");
        UseStoryMissions();
        _request.ClearTime = 41;
        _request.Characters = [CharacterLog(1), null, CharacterLog(0)];

        When("I clear the quest in 41 seconds with one knock-out");
        var response = await FinishQuestAsync();

        Then("I expect only the one knock-out mission");
        var body = await response.ReadGameJsonAsync();
        IdsOf(body.GetProperty("clearQuestMissionIds")).Should().Equal(OneKnockOutMissionId);
        Saved().QuestChapters.Single().ClearedMissionIds.Should().Equal(OneKnockOutMissionId);
    }

    [Fact(DisplayName = "Quest finish should pay only the missions achieved for the first time")]
    public async Task Test36()
    {
        Given("a player who achieved the one knock-out mission before, with 1000 gems");
        UseStoryMissions();
        _player = _player! with
        {
            Gems = 1000,
            QuestChapters =
            [
                new QuestChapterDataModel
                {
                    MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 70,
                    ClearedMissionIds = [OneKnockOutMissionId],
                },
            ],
        };
        _request.ClearTime = 30;

        When("I clear the quest again in 30 seconds with no knock-outs");
        var response = await FinishQuestAsync();

        Then("I expect the other three as new, and 10 + 10 + 30 gems");
        var body = await response.ReadGameJsonAsync();
        IdsOf(body.GetProperty("clearQuestMissionIds")).Should().Equal(CompleteMissionId, RankSMissionId, NoKnockOutMissionId);
        Saved().Gems.Should().Be(1050);
        Saved().QuestChapters.Single().ClearedMissionIds
            .Should().BeEquivalentTo([OneKnockOutMissionId, CompleteMissionId, RankSMissionId, NoKnockOutMissionId]);
    }

    [Fact(DisplayName = "Quest finish should achieve no mission when the quest is lost")]
    public async Task Test37()
    {
        Given("the chapter's missions");
        UseStoryMissions();
        _request.IsCleared = false;
        _request.ClearTime = 10;

        When("I lose the quest");
        var response = await FinishQuestAsync();

        Then("I expect no mission");
        var body = await response.ReadGameJsonAsync();
        IdsOf(body.GetProperty("clearQuestMissionIds")).Should().BeEmpty();
        Saved().QuestChapters.Single().ClearedMissionIds.Should().BeEmpty();
    }

    [Theory(DisplayName = "Quest finish should judge a mission by ")]
    [InlineData("the no-continue rule, met when the battle was not continued", 3, 0, 999, true)]
    [InlineData("an A rank, met at the A time", 1, 3, 60, true)]
    [InlineData("a B rank, not met past the B time", 1, 2, 81, false)]
    [InlineData("a type the server does not judge", 2, 0, 1, false)]
    public async Task Test38(string _, int missionType, int requiredValue, int clearTime, bool isAchieved)
    {
        Given("a chapter with that one mission");
        _missions = [new(RankSMissionId, missionType, requiredValue, MissionRewardGroupId)];
        _request.ClearTime = clearTime;

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect the mission achieved only when its rule is met");
        var ids = IdsOf((await response.ReadGameJsonAsync()).GetProperty("clearQuestMissionIds"));
        (ids.Count == 1).Should().Be(isAchieved);
    }

    [Fact(DisplayName = "Quest finish should not achieve the no-continue mission when the battle was continued")]
    public async Task Test39()
    {
        Given("a chapter whose one mission is to clear without continuing, and a battle continued once");
        _missions = [new(RankSMissionId, 3, 0, MissionRewardGroupId)];
        _player = _player! with { QuestBattle = new QuestBattleDataModel { MasterQuestChapterId = ChapterId, ContinueCount = 1 } };

        When("I clear the quest");
        var response = await FinishQuestAsync();

        Then("I expect no mission achieved and the battle ended");
        IdsOf((await response.ReadGameJsonAsync()).GetProperty("clearQuestMissionIds")).Should().BeEmpty();
        Saved().QuestBattle.Should().BeNull();
    }

    [Fact(DisplayName = "Quest finish should give the episode's memory gem on the first clear of its last area, and name it for the game's modal")]
    public async Task Test40()
    {
        Given("a chapter that is the last area of an episode with a memory gem");
        _questChapter = _questChapter with { MasterMemoryGemId = 4001110001 };

        When("I clear it for the first time");
        var response = await FinishQuestAsync();

        Then("I expect the gem named, sent in the reward, and kept at level 1");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("masterMemoryGemId").GetInt64().Should().Be(4001110001);
        json.GetProperty("reward").GetProperty("memoryGems").EnumerateArray().Single().GetRawText().Should().Be(
            $$"""{"memoryGemId":"m00000001","masterMemoryGemId":4001110001,"exp":0,"level":1,"limitBreakCount":0,"characterId":"","isLocked":false,"registeredAt":{{Defaults.UtcNow.ToUnixTimeSeconds()}}}""");
        Saved().MemoryGems.Should().ContainSingle().Which.MasterMemoryGemId.Should().Be(4001110001);
    }

    [Fact(DisplayName = "Quest finish should not give the episode's memory gem again when the last area was cleared before")]
    public async Task Test41()
    {
        Given("the last area of an episode with a memory gem, cleared before");
        _questChapter = _questChapter with { MasterMemoryGemId = 4001110001 };
        _player = _player! with
        {
            QuestChapters = [new QuestChapterDataModel { MasterQuestChapterId = ChapterId, PlayCount = 1, ClearCount = 1, ClearTime = 5000 }],
        };

        When("I clear it again");
        var response = await FinishQuestAsync();

        Then("I expect no gem");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("masterMemoryGemId").GetInt64().Should().Be(0);
        json.GetProperty("reward").GetProperty("memoryGems").GetArrayLength().Should().Be(0);
        Saved().MemoryGems.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest finish should count the clear toward the quest clear missions and send their new progress")]
    public async Task Test42()
    {
        Given("missions for clearing quests, and a training chapter");
        _masterDataProviderMock.SetUpMissionList();
        _questChapter = _questChapter with { EpisodeType = 2 };

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the daily clear and daily training missions cleared, and a bingo cell one clear further");
        var json = await response.ReadGameJsonAsync();
        var missions = json.GetProperty("missions").EnumerateArray().Select(mission => mission.GetRawText()).ToList();
        missions.Should().Contain(
        [
            $$"""{"masterMissionId":{{TestMissionMasterData.DailyQuestClearId}},"progress":1,"status":2}""",
            $$"""{"masterMissionId":{{TestMissionMasterData.DailyEpisodeClearId}},"progress":1,"status":2}""",
            $$"""{"masterMissionId":{{TestMissionMasterData.FirstCellMissionId}},"progress":1,"status":1}""",
        ]);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.DailyQuestClearId && mission.Count == 1);
    }

    [Fact(DisplayName = "Quest finish should not count a quest that was not cleared")]
    public async Task Test43()
    {
        Given("missions for clearing quests");
        _masterDataProviderMock.SetUpMissionList();

        When("I finish the quest without clearing it");
        _request.IsCleared = false;
        var response = await FinishQuestAsync();

        Then("I expect no quest clear mission sent");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("missions").EnumerateArray()
            .Select(mission => mission.GetProperty("masterMissionId").GetInt64())
            .Should().NotContain(TestMissionMasterData.DailyQuestClearId);
    }

    [Fact(DisplayName = "Quest finish should put the episode's memory gem in the gift box, still named, when the gem box is full")]
    public async Task Test44()
    {
        Given("the last area of an episode with a memory gem, and a player whose gem box of 1 is full");
        _questChapter = _questChapter with { MasterMemoryGemId = 4001110001 };
        _masterDataProviderMock
            .Setup(a => a.DefineValueOf("MEMORY_GEM_MAX_POSSESSION_COUNT_DEFAULT"))
            .Returns(1);
        _player = _player! with { MemoryGems = [new MemoryGemDataModel { MemoryGemId = "m00000001", MasterMemoryGemId = 4001000001 }] };

        When("I clear it for the first time");
        var response = await FinishQuestAsync();

        Then("I expect the gem named, no gem kept, and the gem sent as a gift");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("masterMemoryGemId").GetInt64().Should().Be(4001110001);
        json.GetProperty("reward").GetProperty("memoryGems").GetArrayLength().Should().Be(0);
        var gift = json.GetProperty("reward").GetProperty("gifts").EnumerateArray().Single();
        gift.GetProperty("rewardType").GetInt32().Should().Be(QuestRewardMasterInfo.MemoryGemRewardType);
        gift.GetProperty("itemId").GetInt64().Should().Be(4001110001);

        Then("I expect the gift saved and the gem box unchanged");
        Saved().MemoryGems.Should().ContainSingle();
        Saved().Gifts.Should().ContainSingle().Which.ItemId.Should().Be(4001110001);
    }

    [Fact(DisplayName = "Quest finish should send the party unchanged when the quest is lost, so the results screen shows its levels")]
    public async Task Test45()
    {
        Given("a lost quest");
        _request.IsCleared = false;

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the party's character at its own level and exp, with no exp given");
        var body = await response.ReadGameJsonAsync();
        body.GetProperty("unitExp").GetInt32().Should().Be(0);
        var character = body.GetProperty("reward").GetProperty("characters").EnumerateArray().Single();
        character.GetProperty("level").GetInt32().Should().Be(1);
        character.GetProperty("exp").GetInt32().Should().Be(0);
    }

    [Fact(DisplayName = "Quest finish should count skills and special attacks toward the battle missions, and keep a better combo")]
    public async Task Test46()
    {
        Given("battle missions, a best combo of 60 so far, and a battle with 5 skills, 4 special attacks and a 120-hit combo");
        _masterDataProviderMock.SetUpMissionList();
        _player = _player! with { Missions = [TestMissionMasterData.Record(TestMissionMasterData.MaxComboMissionId, 60, MissionStatus.Progress)] };
        _request.Skills = [SkillLog(3), SkillLog(2)];
        _request.SpecialAttacks = [SkillLog(4)];
        _request.ComboMaxCount = 120;

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the skill and special attack missions counted, and the combo mission cleared, shown at its goal");
        var json = await response.ReadGameJsonAsync();
        var missions = json.GetProperty("missions").EnumerateArray().Select(mission => mission.GetRawText()).ToList();
        missions.Should().Contain(
        [
            $$"""{"masterMissionId":{{TestMissionMasterData.SkillMissionId}},"progress":5,"status":1}""",
            $$"""{"masterMissionId":{{TestMissionMasterData.SpecialAttackMissionId}},"progress":4,"status":1}""",
            $$"""{"masterMissionId":{{TestMissionMasterData.MaxComboMissionId}},"progress":100,"status":2}""",
        ]);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.MaxComboMissionId && mission.Count == 120);
    }

    [Fact(DisplayName = "Quest finish should keep the best combo when a battle's combo is lower")]
    public async Task Test47()
    {
        Given("a best combo of 60 so far, and a battle with a 40-hit combo");
        _masterDataProviderMock.SetUpMissionList();
        _player = _player! with { Missions = [TestMissionMasterData.Record(TestMissionMasterData.MaxComboMissionId, 60, MissionStatus.Progress)] };
        _request.ComboMaxCount = 40;

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the combo mission not sent, and still at 60");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("missions").EnumerateArray()
            .Select(mission => mission.GetProperty("masterMissionId").GetInt64())
            .Should().NotContain(TestMissionMasterData.MaxComboMissionId);
        Saved().Missions.Should().Contain(mission => mission.MasterMissionId == TestMissionMasterData.MaxComboMissionId && mission.Count == 60);
    }

    [Fact(DisplayName = "Quest finish should count a lost battle's special attacks")]
    public async Task Test48()
    {
        Given("battle missions, and a lost battle with 2 special attacks");
        _masterDataProviderMock.SetUpMissionList();
        _request.IsCleared = false;
        _request.SpecialAttacks = [SkillLog(2)];

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the special attack mission at 2");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("missions").EnumerateArray().Select(mission => mission.GetRawText())
            .Should().Contain($$"""{"masterMissionId":{{TestMissionMasterData.SpecialAttackMissionId}},"progress":2,"status":1}""");
    }

    [Fact(DisplayName = "Quest finish should end the abyss try, add up the boss damage and count the allies' uses when an abyss floor is lost")]
    public async Task Test49()
    {
        Given("an abyss run, and a lost abyss floor where the boss took 120 and 30 damage at the third stage");
        SetUpAbyss(floor: 4);
        _request.IsCleared = false;
        _request.QuestStage = 3;
        _request.Enemies = [JsonNode.Parse("""{"enemyId":0,"damage":120}"""), JsonNode.Parse("""{"enemyId":1,"damage":30}""")];

        When("I finish it");
        var response = await FinishQuestAsync();

        Then("I expect the run sent with the try over, the damage, the stage, and the avatar's use");
        var abyss = (await response.ReadGameJsonAsync()).GetProperty("abyss");
        abyss.GetProperty("abyss").GetRawText().Should().Be(
            $$$"""{"masterAbyssId":{{{AbyssId}}},"isChallenging":false,"isSectionStarted":true,"clearedSectionQuestNumber":0,"bossDamage":150,"questStage":3,"maxMasterQuestChapterId":0,"cursorMasterQuestChapterId":0,"abyssStartedAt":{{{Defaults.UtcNowUnixSeconds}}}}""");
        abyss.GetProperty("abyssCharacters").EnumerateArray()
            .Select(character => (character.GetProperty("characterId").GetString(), character.GetProperty("useCount").GetInt32()))
            .Should().Equal(("c00000001", 1));
    }

    [Fact(DisplayName = "Quest finish should pay the floor reward and set the checkpoint when an abyss checkpoint floor is cleared for the first time")]
    public async Task Test50()
    {
        Given("an abyss run, and floor 10 with its reward");
        SetUpAbyss(floor: 10);

        When("I clear floor 10");
        var response = await FinishQuestAsync();

        Then("I expect the floor reward listed and paid, and the run at its checkpoint with the allies freed");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("abyssClearRewardIds").GetRawText().Should().Be($"[{AbyssRewardId}]");
        json.GetProperty("abyss").GetProperty("abyss").GetProperty("cursorMasterQuestChapterId").GetInt64().Should().Be(ChapterId);
        json.GetProperty("abyss").GetProperty("abyss").GetProperty("isSectionStarted").GetBoolean().Should().BeFalse();
        json.GetProperty("abyss").GetProperty("abyssCharacters").GetArrayLength().Should().Be(0);
        Saved().Points.Should().Contain(point => point.MasterId == SkeinId && point.Quantity == 10);
    }

    [Fact(DisplayName = "Quest finish should pay the tower rewards of the floors a tower quest reaches when it is cleared for the first time")]
    public async Task Test51()
    {
        Given("a tower quest from floor 9 to floor 10, with a reward at floor 10");
        _questChapter = _questChapter with { ChapterNum = 10, ChapterUnlockValue = 1101000 };
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(1101000))
            .Returns(_questChapter with { MasterQuestChapterId = 1101000, ChapterNum = 9 });
        _masterDataProviderMock
            .Setup(a => a.TowerClearRewardsOf(EpisodeId))
            .Returns([new FloorRewardMasterInfo(TowerRewardId, FloorRewardGroupId, 10, ReleaseWindow.Always)]);
        SetUpFloorReward(SpellShardId);

        When("I clear it");
        var response = await FinishQuestAsync();

        Then("I expect the floor reward listed and the spell shards paid");
        var json = await response.ReadGameJsonAsync();
        json.GetProperty("towerClearRewardIds").GetRawText().Should().Be($"[{TowerRewardId}]");
        Saved().Points.Should().Contain(point => point.MasterId == SpellShardId && point.Quantity == 10);
    }

    #region Helpers

    private void SetUpAbyss(int floor)
    {
        _questChapter = _questChapter with { ChapterNum = floor, ChapterUnlockValue = 1101000 };
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(1101000))
            .Returns(_questChapter with { MasterQuestChapterId = 1101000, ChapterNum = floor - 2 });
        _masterDataProviderMock
            .Setup(a => a.AbyssOfEpisode(EpisodeId))
            .Returns(new AbyssMasterInfo(AbyssId, EpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always));
        _masterDataProviderMock
            .Setup(a => a.AbyssClearRewardsOf(EpisodeId))
            .Returns([new FloorRewardMasterInfo(AbyssRewardId, FloorRewardGroupId, 10, ReleaseWindow.Always)]);
        SetUpFloorReward(SkeinId);
        _player = _player! with
        {
            Abysses =
            [
                new AbyssDataModel
                {
                    MasterAbyssId = AbyssId,
                    IsChallenging = true,
                    IsSectionStarted = true,
                    QuestStage = 1,
                    StartedAt = Defaults.UtcNowUnixSeconds,
                    ChallengeCount = 1,
                    LastChallengedAt = Defaults.UtcNowUnixSeconds,
                },
            ],
        };
    }

    private void SetUpFloorReward(long pointId) =>
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(FloorRewardGroupId))
            .Returns([new QuestRewardMasterInfo(7201, FloorRewardGroupId, QuestRewardMasterInfo.PointRewardType, pointId, 10)]);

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

    private static List<long> IdsOf(JsonElement array) => [.. array.EnumerateArray().Select(id => id.GetInt64())];

    private static LotteryEquipmentMasterInfo FixedReward(long id, long masterRewardId, int rate) =>
        new(id, 1, LotteryEquipmentMasterInfo.FixedRewardType, 0, 0, EquipmentTypes.None, masterRewardId, rate);

    private PlayerDataModel Saved() =>
        _gameDatabaseProviderMock.Invocations.Last(invocation => invocation.Method.Name == nameof(IGameDatabaseProvider.UpdatePlayerAsync)).Arguments[0] as PlayerDataModel
            ?? throw new InvalidOperationException("No player was saved.");

    private Task<HttpResponseMessage> FinishQuestAsync() =>
        _httpClient.PostGameAsync("/api/quest/finish", _request, Defaults.PlayerId);

    private static IEnumerable<string> RawTextsOf(IEnumerable<JsonElement> elements) =>
        elements.Select(element => element.GetRawText());

    private sealed record QuestFinishResponse(
        int Code,
        bool IsFirstCleared,
        int UserExp,
        int CharacterExp,
        int UnitExp,
        int Lucre,
        IReadOnlyList<long> ClearRewardIds,
        IReadOnlyList<QuestPartyCharacterStructViewModel> PartyCharacters,
        UserStatusViewModel UserStatus,
        QuestChapterStructViewModel QuestChapter,
        RewardResponse Reward,
        IReadOnlyList<long> DropRewardIds);

    private sealed record RewardResponse(
        IReadOnlyList<JsonElement> Items,
        IReadOnlyList<JsonElement> Points,
        IReadOnlyList<JsonElement> Gems,
        IReadOnlyList<JsonElement> LotteryEquipmentRewards);

    #endregion
}
