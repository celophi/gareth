using Gareth.Api.Tests.Common;
using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Exchanges;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.LoginBonuses;
using Gareth.Domain.Lotteries;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Missions;
using Gareth.Domain.Parties;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Gareth.Domain.Staminas;
using Gareth.Domain.Tutorials;

namespace Gareth.Api.Tests.Unit.Domain;

public class PlayerAbyssAndTowerTests
{
    private const long AbyssId = 900100000002;
    private const long ClosedAbyssId = 900100000001;
    private const long AbyssEpisodeId = 200000041010;
    private const long ClosedAbyssEpisodeId = 200000041001;
    private const long TowerEpisodeId = 200000040001;
    private const long StoryEpisodeId = 200000010006;
    private const long StoryChapterId = 210010006111;
    private const long AbyssFloor8Id = 210041010108;
    private const long AbyssFloor10Id = 210041010110;
    private const long TowerFloor2Id = 210040001202;
    private const long TowerFloor9Id = 210040001209;
    private const long TowerFloor10Id = 210040001210;
    private const long TowerFloor12Id = 210040001212;
    private const long TowerReward10Id = 360004000101;
    private const long TowerReward20Id = 360004000102;
    private const long LateTowerRewardId = 360004000103;
    private const long AbyssReward10Id = 350004101001;
    private const long TowerRewardGroupId = 420035001003;
    private const long AbyssRewardGroupId = 420035002001;
    private const long SpellShardId = 401030001;
    private const long SkeinId = 401030101;

    private static readonly DateTimeOffset Now = Defaults.RegisteredAt;

    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IEquipmentLotteryService> _equipmentLotteryServiceMock = new();

    private readonly AbyssMasterInfo _abyss = new(AbyssId, AbyssEpisodeId, 100, 10, 2, 5, 2, ReleaseWindow.Always);
    private readonly AbyssMasterInfo _closedAbyss = new(ClosedAbyssId, ClosedAbyssEpisodeId, 30, 3, 2, 5, 2, ReleaseWindow.Never);

    private readonly Dictionary<long, QuestChapterMasterInfo> _chapters = new()
    {
        [StoryChapterId] = Chapter(StoryChapterId, StoryEpisodeId, 11, 0),
        [AbyssFloor8Id] = Chapter(AbyssFloor8Id, AbyssEpisodeId, 8, 210041010106),
        [AbyssFloor10Id] = Chapter(AbyssFloor10Id, AbyssEpisodeId, 10, AbyssFloor8Id),
        [TowerFloor2Id] = Chapter(TowerFloor2Id, TowerEpisodeId, 2, StoryChapterId),
        [TowerFloor9Id] = Chapter(TowerFloor9Id, TowerEpisodeId, 9, 210040001207),
        [TowerFloor10Id] = Chapter(TowerFloor10Id, TowerEpisodeId, 10, TowerFloor9Id),
        [TowerFloor12Id] = Chapter(TowerFloor12Id, TowerEpisodeId, 12, TowerFloor9Id),
    };

    public PlayerAbyssAndTowerTests()
    {
        _masterDataProviderMock.Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => _chapters.TryGetValue(chapterId, out var chapter) ? chapter : Chapter(chapterId, 0, 0, 0));
        _masterDataProviderMock.Setup(a => a.Abysses()).Returns([_abyss, _closedAbyss]);
        _masterDataProviderMock.Setup(a => a.FindAbyss(AbyssId)).Returns(_abyss);
        _masterDataProviderMock.Setup(a => a.FindAbyss(ClosedAbyssId)).Returns(_closedAbyss);
        _masterDataProviderMock.Setup(a => a.AbyssOfEpisode(AbyssEpisodeId)).Returns(_abyss);
        _masterDataProviderMock.Setup(a => a.AbyssRecoveryPriceOf(It.IsAny<int>())).Returns((int sortOrder) => sortOrder * 100);
        _masterDataProviderMock.Setup(a => a.TowerClearRewardsOf(TowerEpisodeId)).Returns(
        [
            new(TowerReward10Id, TowerRewardGroupId, 10, ReleaseWindow.Always),
            new(TowerReward20Id, TowerRewardGroupId, 20, ReleaseWindow.Always),
            new(LateTowerRewardId, TowerRewardGroupId, 10, ReleaseWindow.Never),
        ]);
        _masterDataProviderMock.Setup(a => a.AbyssClearRewardsOf(AbyssEpisodeId)).Returns(
        [
            new(AbyssReward10Id, AbyssRewardGroupId, 10, ReleaseWindow.Always),
        ]);
        _masterDataProviderMock.Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                TowerRewardGroupId => [new(1, groupId, QuestRewardMasterInfo.PointRewardType, SpellShardId, 10)],
                AbyssRewardGroupId => [new(2, groupId, QuestRewardMasterInfo.PointRewardType, SkeinId, 10)],
                _ => [],
            });
    }

    [Fact(DisplayName = "Player should list only the abysses that are open, each with a fresh record when the player has never entered")]
    public void Test1()
    {
        Given("a new player");
        var player = PlayerWith(0);

        When("I list the abysses");
        var records = player.AbyssRecords(_masterDataProviderMock.Object, Now);

        Then("I expect the open abyss only, with both tries");
        records.Should().ContainSingle().Which.Should().BeEquivalentTo(new { MasterAbyssId = AbyssId, IsChallenging = false, ChallengeCount = 0 });
        player.StoredAbyssRecords.Should().BeEmpty();
    }

    [Theory(DisplayName = "Player should refuse to enter an abyss when ")]
    [InlineData("it doesn't exist", 900199999999)]
    [InlineData("it isn't open", ClosedAbyssId)]
    public void Test2(string _, long masterAbyssId)
    {
        Given("a new player");
        var player = PlayerWith(0);

        When("I enter that abyss");
        var start = () => player.StartAbyss(masterAbyssId, _masterDataProviderMock.Object, Now);

        Then("I expect the abyss not found");
        start.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.AbyssNotFound);
    }

    [Fact(DisplayName = "Player should pay the price of each bought try in turn when buying abyss tries")]
    public void Test3()
    {
        Given("a player with 1000 gems who bought one try today");
        var player = PlayerWith(1000);
        player.RecoverAbyss(AbyssId, 1, _masterDataProviderMock.Object, Now);

        When("I buy two more");
        var record = player.RecoverAbyss(AbyssId, 2, _masterDataProviderMock.Object, Now);

        Then("I expect the first try at 100, then 200 and 300, and three bought today");
        player.Gems.Should().Be(400);
        record.DailyRecoveryChallengeCount.Should().Be(3);
    }

    [Fact(DisplayName = "Player should refuse to buy an abyss try when the player hasn't enough gems")]
    public void Test4()
    {
        Given("a player with 50 gems");
        var player = PlayerWith(50);

        When("I buy a try");
        var recover = () => player.RecoverAbyss(AbyssId, 1, _masterDataProviderMock.Object, Now);

        Then("I expect too few gems");
        recover.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.GemsInsufficient);
    }

    [Fact(DisplayName = "Player should go back to the checkpoint when giving up an abyss run")]
    public void Test5()
    {
        Given("a player in a run");
        var player = PlayerWith(0);
        player.StartAbyss(AbyssId, _masterDataProviderMock.Object, Now);

        When("I give up");
        var record = player.GiveUpAbyss(AbyssId, _masterDataProviderMock.Object, Now);

        Then("I expect the run over");
        record.IsChallenging.Should().BeFalse();
        player.StoredAbyssRecords.Should().ContainSingle().Which.IsChallenging.Should().BeFalse();
    }

    [Fact(DisplayName = "Player should get the floor 10 reward and the run's state when clearing an abyss checkpoint for the first time")]
    public void Test6()
    {
        Given("a player in a run");
        var player = PlayerWith(0);
        player.StartAbyss(AbyssId, _masterDataProviderMock.Object, Now);

        When("I clear floor 10");
        var outcome = FinishQuest(player, AbyssFloor10Id, true);

        Then("I expect the floor 10 reward and the checkpoint in the outcome");
        outcome.AbyssClearRewardIds.Should().Equal(AbyssReward10Id);
        outcome.Abyss.Should().BeEquivalentTo(new { MasterAbyssId = AbyssId, CheckpointMasterQuestChapterId = AbyssFloor10Id });
        player.Points.Of(SkeinId).Quantity.Should().Be(10);
    }

    [Fact(DisplayName = "Player should not get an abyss floor reward again when clearing the floor a second time")]
    public void Test7()
    {
        Given("a player who cleared floor 10 and retreated");
        var player = PlayerWith(0);
        player.StartAbyss(AbyssId, _masterDataProviderMock.Object, Now);
        FinishQuest(player, AbyssFloor10Id, true);
        player.GiveUpAbyss(AbyssId, _masterDataProviderMock.Object, Now);
        player.StartAbyss(AbyssId, _masterDataProviderMock.Object, Now);

        When("I clear floor 10 again");
        var outcome = FinishQuest(player, AbyssFloor10Id, true);

        Then("I expect no reward the second time");
        outcome.AbyssClearRewardIds.Should().BeEmpty();
        player.Points.Of(SkeinId).Quantity.Should().Be(10);
    }

    [Fact(DisplayName = "Player should have no abyss state in the outcome when the quest isn't in an abyss")]
    public void Test8()
    {
        Given("a new player");
        var player = PlayerWith(0);

        When("I clear a tower floor");
        var outcome = FinishQuest(player, TowerFloor2Id, true);

        Then("I expect no abyss in the outcome");
        outcome.Abyss.Should().BeNull();
        outcome.AbyssClearRewardIds.Should().BeEmpty();
    }

    [Theory(DisplayName = "Player should get the released tower rewards for the floors a tower quest reaches when ")]
    [InlineData("the quest is the floor itself", TowerFloor10Id, new[] { TowerReward10Id })]
    [InlineData("the quest spans the floor", TowerFloor12Id, new[] { TowerReward10Id })]
    [InlineData("the quest ends below it", TowerFloor9Id, new long[0])]
    [InlineData("the quest starts after a story chapter", TowerFloor2Id, new long[0])]
    public void Test9(string _, long chapterId, long[] expected)
    {
        Given("a new player");
        var player = PlayerWith(0);

        When("I clear the tower quest");
        var outcome = FinishQuest(player, chapterId, true);

        Then("I expect the rewards of those floors, each paid");
        outcome.TowerClearRewardIds.Should().Equal(expected);
        player.Points.Of(SpellShardId).Quantity.Should().Be(10 * expected.Length);
    }

    [Theory(DisplayName = "Player should not get a tower reward when ")]
    [InlineData("the floor was cleared before", true)]
    [InlineData("the floor is failed", false)]
    public void Test10(string _, bool clearedBefore)
    {
        Given("a player");
        var player = PlayerWith(0);
        if (clearedBefore)
        {
            FinishQuest(player, TowerFloor10Id, true);
        }

        When("I finish floor 10");
        var outcome = FinishQuest(player, TowerFloor10Id, clearedBefore);

        Then("I expect no new tower reward");
        outcome.TowerClearRewardIds.Should().BeEmpty();
        player.Points.Of(SpellShardId).Quantity.Should().Be(clearedBefore ? 10 : 0);
    }

    [Fact(DisplayName = "Player should count tower floors from zero when the quest unlocks after a chapter of another episode")]
    public void Test11()
    {
        Given("the first tower quest, opened by a story chapter, that spans floor 10");
        _chapters[TowerFloor10Id] = Chapter(TowerFloor10Id, TowerEpisodeId, 10, StoryChapterId);

        When("I list the rewards it reaches");
        var rewards = FloorRewards.ReachedBy(
            _chapters[TowerFloor10Id], _masterDataProviderMock.Object.TowerClearRewardsOf(TowerEpisodeId), _masterDataProviderMock.Object, Now, GameRegion.Americas);

        Then("I expect floor 10's released reward, not the story chapter's number");
        rewards.Select(reward => reward.Id).Should().Equal(TowerReward10Id);
    }

    #region Helpers

    private static QuestChapterMasterInfo Chapter(long chapterId, long episodeId, int floor, long unlockValue) =>
        new(chapterId, episodeId, 0, 0, 0, 0, 0, 0, 0, 0) { ChapterNum = floor, ChapterUnlockValue = unlockValue };

    private static Player PlayerWith(int gems) =>
        Player.Reconstitute(
            AccountNumber.From(Defaults.AccountNumber), PlayerProfile.Unnamed, TutorialLog.Empty, GameRegion.Americas, UserRank.Starting, Defaults.RegisteredAt,
            new Wallet(gems, [], []), Armory.Empty, Roster.Empty, PartyBook.Starter, QuestLog.Empty,
            StaminaBars.Full, GiftBox.Empty, new LotteryBook([]), ExchangeLedger.Empty, LoginBonusCalendar.Empty, MemoryGemCase.Empty, MissionLog.Empty);

    private QuestFinishOutcome FinishQuest(Player player, long chapterId, bool isCleared) =>
        player.FinishQuest(new QuestPlay(chapterId, isCleared, 30, [], [], []), _masterDataProviderMock.Object, _equipmentLotteryServiceMock.Object, Now);

    #endregion
}
