using Gareth.Domain.Equipments;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Quests;

public class PlayerQuestDropsTests
{
    private const long ChapterId = 210025001131;
    private const long OtherChapterId = 210025001132;
    private const long SerumGroupId = 2017000;
    private const long CandyGroupId = 2017002;
    private const long TitleGroupId = 4000001;
    private const long SerumDropId = 2017000101;
    private const long LucreDropId = 2017000201;
    private const long CandyDropId = 2017002001;
    private const long TitleDropId = 4000001001;
    private const long SerumRewardGroupId = 41;
    private const long LucreRewardGroupId = 42;
    private const long CandyRewardGroupId = 43;
    private const long TitleRewardGroupId = 44;
    private const long SerumId = 1030001;
    private const long CandyId = 1010001;

    private readonly Player _player = Player.Enroll(AccountNumber.From(Defaults.AccountNumber), Defaults.RegisteredAt);
    private readonly Mock<IMasterDataProvider> _masterDataProviderMock = new() { DefaultValueProvider = EmptyListDefaultValueProvider.Instance };
    private readonly Mock<IEquipmentLotteryService> _equipmentLotteryServiceMock = new();
    private readonly Mock<IRandomProvider> _randomProviderMock = new();

    private readonly List<QuestDropMasterInfo> _drops =
    [
        new(SerumDropId, SerumGroupId, 1, 10000, SerumRewardGroupId),
        new(LucreDropId, SerumGroupId, 2, 10000, LucreRewardGroupId),
        new(CandyDropId, CandyGroupId, 1, 10000, CandyRewardGroupId),
        new(TitleDropId, TitleGroupId, 1, 10000, TitleRewardGroupId),
    ];

    public PlayerQuestDropsTests()
    {
        _masterDataProviderMock
            .Setup(a => a.GetQuestChapter(It.IsAny<long>()))
            .Returns((long chapterId) => new QuestChapterMasterInfo(chapterId, 1, 0, 0, 0, 100, 0, 0, 0, 0));
        _masterDataProviderMock
            .Setup(a => a.QuestMissionsOf(It.IsAny<int>()))
            .Returns(Array.Empty<QuestMissionMasterInfo>());
        _masterDataProviderMock
            .Setup(a => a.QuestRewardsOf(It.IsAny<long>()))
            .Returns((long groupId) => groupId switch
            {
                SerumRewardGroupId => [new(1, groupId, RewardType.Item, SerumId, 2)],
                LucreRewardGroupId => [new(2, groupId, RewardType.Point, Balances.LucrePointId, 50)],
                CandyRewardGroupId => [new(3, groupId, RewardType.Item, CandyId, 1)],
                TitleRewardGroupId => [new(4, groupId, RewardType.Title, 600210305001, 1)],
                _ => [],
            });
        _masterDataProviderMock
            .Setup(a => a.QuestDropsOf(It.IsAny<long>()))
            .Returns((long groupId) => [.. _drops.Where(drop => drop.MasterQuestDropGroupId == groupId)]);
        _masterDataProviderMock
            .Setup(a => a.FindQuestDrop(It.IsAny<long>()))
            .Returns((long dropId) => _drops.FirstOrDefault(drop => drop.MasterQuestDropId == dropId));
        _masterDataProviderMock
            .Setup(a => a.TreasureChestsOf(It.IsAny<long>()))
            .Returns([]);
    }

    [Fact(DisplayName = "Player should roll the drops of each enemy that has a drop group when a quest starts, and keep them as the battle in progress")]
    public void Test1()
    {
        When("I start a quest with an enemy of each drop group, an enemy without one, and the first enemy listed twice");
        QuestEnemy[] enemies = [new(5, SerumGroupId), new(6, CandyGroupId), new(7, 0), new(5, CandyGroupId)];
        var battle = StartQuest(enemies);

        Then("I expect the drops of the first two enemies only, once each, with every enemy kept for a resume");
        battle.Should().BeEquivalentTo(new QuestBattle(
            ChapterId,
            [new QuestEnemyDrops(5, [SerumDropId, LucreDropId]), new QuestEnemyDrops(6, [CandyDropId])])
        {
            PartyId = 1,
            Roster = enemies,
        });
        battle.DropsOf(7).Should().BeEmpty();
        _player.QuestBattle.Should().BeSameAs(battle);
    }

    [Fact(DisplayName = "Player should leave out a drop that gives something Gareth can't keep, such as a title, and an enemy left with nothing")]
    public void Test2()
    {
        Given("a drop group whose only drop gives a title, and one whose rewards are missing");
        _drops.Add(new(5000001, 5000, 1, 10000, 999));

        When("I start a quest with an enemy of each");
        var battle = StartQuest(new QuestEnemy(5, TitleGroupId), new QuestEnemy(6, 5000));

        Then("I expect no drops at all");
        battle.Enemies.Should().BeEmpty();
    }

    [Fact(DisplayName = "Player should pay each enemy's drops once for each defeat when the quest is cleared, and end the battle")]
    public void Test3()
    {
        Given("a quest was started with two enemies that drop");
        StartQuest(new QuestEnemy(5, SerumGroupId), new QuestEnemy(6, CandyGroupId));

        When("I clear it, having defeated the first enemy twice, the second once, and an enemy without drops");
        var outcome = FinishQuest(ChapterId, true, new QuestEnemyDefeat(5, 2), new QuestEnemyDefeat(6, 1), new QuestEnemyDefeat(7, 3));

        Then("I expect every drop once for each defeat, in the order of the enemies");
        outcome.DropRewardIds.Should().Equal(SerumDropId, LucreDropId, SerumDropId, LucreDropId, CandyDropId);

        Then("I expect the items and lucre to be added, with the lucre on top of the clear reward");
        outcome.Granted.Items.Should().Equal(new Balance(SerumId, 4), new Balance(CandyId, 1));
        outcome.Granted.Points.Should().Equal(new Balance(Balances.LucrePointId, 200));
        _player.Items.Of(SerumId).Quantity.Should().Be(4);
        _player.Points.Of(Balances.LucrePointId).Quantity.Should().Be(200);

        Then("I expect the battle to be over");
        _player.QuestBattle.Should().BeNull();
    }

    [Theory(DisplayName = "Player should pay no drops, and end the battle, when ")]
    [InlineData("the battle is lost", ChapterId, false)]
    [InlineData("another quest is finished than the one started", OtherChapterId, true)]
    public void Test4(string _, long finishedChapterId, bool isCleared)
    {
        Given("a quest was started with an enemy that drops");
        StartQuest(new QuestEnemy(5, SerumGroupId));

        When("I finish with the enemy defeated");
        var outcome = FinishQuest(finishedChapterId, isCleared, new QuestEnemyDefeat(5, 1));

        Then("I expect no drops, and no battle in progress");
        outcome.DropRewardIds.Should().BeEmpty();
        _player.Items.Of(SerumId).Quantity.Should().Be(0);
        _player.QuestBattle.Should().BeNull();
    }

    [Fact(DisplayName = "Player should list the same drops but pay them only once when the same finish is sent again, as the game's Retry does")]
    public void Test5()
    {
        Given("a quest was started and finished with a clear");
        StartQuest(new QuestEnemy(5, SerumGroupId));
        FinishQuest(ChapterId, true, new QuestEnemyDefeat(5, 1));

        When("I send the same finish again");
        var outcome = FinishQuest(ChapterId, true, new QuestEnemyDefeat(5, 1));

        Then("I expect the first finish's drops listed again, and the serums and lucre drop of the first time only");
        outcome.DropRewardIds.Should().Equal(SerumDropId, LucreDropId);
        _player.Items.Of(SerumId).Quantity.Should().Be(2);
        _player.Points.Of(Balances.LucrePointId).Quantity.Should().Be(250);
        _player.LastPaidQuestDrops.Should().BeEquivalentTo(new PaidQuestDrops(ChapterId, [SerumDropId, LucreDropId]));
    }

    [Theory(DisplayName = "Player should list no drops for a finish without a battle in progress when ")]
    [InlineData("the last finish was another quest", OtherChapterId, true)]
    [InlineData("the last finish was a lost battle", ChapterId, false)]
    public void Test6(string _, long lastChapterId, bool lastCleared)
    {
        Given("the last finish, after a start of this quest");
        StartQuest(new QuestEnemy(5, SerumGroupId));
        FinishQuest(lastChapterId, lastCleared, new QuestEnemyDefeat(5, 1));

        When("I clear this quest with no battle in progress");
        var outcome = FinishQuest(ChapterId, true, new QuestEnemyDefeat(5, 1));

        Then("I expect no drops listed or paid");
        outcome.DropRewardIds.Should().BeEmpty();
        _player.Items.Of(SerumId).Quantity.Should().Be(0);
    }

    [Fact(DisplayName = "Player should list no drops for a finish when no quest was ever finished or started")]
    public void Test7()
    {
        When("I clear a quest that was never started");
        var outcome = FinishQuest(ChapterId, true, new QuestEnemyDefeat(5, 1));

        Then("I expect no drops, and nothing remembered");
        outcome.DropRewardIds.Should().BeEmpty();
        _player.LastPaidQuestDrops.Should().BeNull();
    }

    [Theory(DisplayName = "Player should pay an enemy's drops ")]
    [InlineData("no times when the defeat count is below zero", -3, 0)]
    [InlineData("no times when the enemy was not defeated", 0, 0)]
    [InlineData("at most 99 times when the defeat count is higher", int.MaxValue, Player.MostDefeatsPaid)]
    public void Test8(string _, int defeatCount, int expectedTimes)
    {
        Given("a quest was started with an enemy that drops a candy");
        StartQuest(new QuestEnemy(6, CandyGroupId));

        When("I clear it with the defeat count");
        var outcome = FinishQuest(ChapterId, true, new QuestEnemyDefeat(6, defeatCount));

        Then("I expect the candy that many times");
        outcome.DropRewardIds.Should().Equal(Enumerable.Repeat(CandyDropId, expectedTimes));
        _player.Items.Of(CandyId).Quantity.Should().Be(expectedTimes);
    }

    [Fact(DisplayName = "Player should count an enemy once when the finish lists it twice")]
    public void Test9()
    {
        Given("a quest was started with an enemy that drops a candy");
        StartQuest(new QuestEnemy(6, CandyGroupId));

        When("I clear it with the enemy listed twice");
        var outcome = FinishQuest(ChapterId, true, new QuestEnemyDefeat(6, 1), new QuestEnemyDefeat(6, 5));

        Then("I expect the first entry's defeats only");
        outcome.DropRewardIds.Should().Equal(CandyDropId);
    }

    [Fact(DisplayName = "Player should skip a drop that is no longer in the game data when the quest is finished")]
    public void Test10()
    {
        Given("a battle in progress with a drop the game data no longer has");
        var player = TestPlayers.With(parts => parts with
        {
            QuestLog = new QuestLog([], new QuestBattle(ChapterId, [new QuestEnemyDrops(6, [CandyDropId, 999])]), null),
        });

        When("I clear the quest");
        var outcome = player.FinishQuest(
            new QuestPlay(ChapterId, true, 1000, [], [], [new(6, 1)]),
            _masterDataProviderMock.Object,
            _equipmentLotteryServiceMock.Object,
            Defaults.RegisteredAt);

        Then("I expect the drop that still exists only");
        outcome.DropRewardIds.Should().Equal(CandyDropId);
    }

    [Theory(DisplayName = "Player should consume selected boosts ")]
    [InlineData("once on clear", ChapterId, true, 1)]
    [InlineData("zero times on defeat", ChapterId, false, 2)]
    [InlineData("zero times for another chapter", OtherChapterId, true, 2)]
    public void Test11(string _, long chapter, bool cleared, int remaining)
    {
        Given("a battle with both boosts, a repeated cookie and an unrelated item ID");
        const long cookie = Balances.CuriousCookieItemId;
        const long incense = Balances.AmpleIncenseItemId;
        _player.Items.Receive([new Balance(cookie, 2), new Balance(incense, 2), new Balance(CandyId, 2)]);
        var start = new QuestStart(ChapterId, [], false) { BoostItemIds = [cookie, cookie, incense, CandyId] };
        _player.StartQuest(start, _masterDataProviderMock.Object, _randomProviderMock.Object, true, Defaults.UtcNow);

        When("the finish request also reports a cookie");
        var play = new QuestPlay(chapter, cleared, 1000, [], [new Balance(cookie, 1)], []);
        var outcome = _player.FinishQuest(play, _masterDataProviderMock.Object, _equipmentLotteryServiceMock.Object, Defaults.RegisteredAt);

        Then("I expect only the selected boosts to change on a matching clear");
        outcome.Granted.Items.Where(item => item.MasterId == cookie || item.MasterId == incense)
            .Should().BeEquivalentTo(remaining == 1 ? new Balance[] { new(cookie, 1), new(incense, 1) } : []);
        _player.Items.Of(cookie).Quantity.Should().Be(remaining);
        _player.Items.Of(incense).Quantity.Should().Be(remaining);
        _player.Items.Of(CandyId).Quantity.Should().Be(2);
    }

    [Fact(DisplayName = "Player should charge a cookie only once when a clear is reported twice")]
    public void Test12()
    {
        Given("a cleared quest with one cookie selected from a full inventory");
        const long cookie = Balances.CuriousCookieItemId;
        _player.Items.Receive([new Balance(cookie, Balances.ItemLimit)]);
        var start = new QuestStart(ChapterId, [], false) { BoostItemIds = [cookie] };
        _player.StartQuest(start, _masterDataProviderMock.Object, _randomProviderMock.Object, true, Defaults.UtcNow);
        FinishQuest(ChapterId, true);

        When("the same clear is reported again");
        FinishQuest(ChapterId, true);

        Then("I expect one cookie to have been spent");
        _player.Items.Of(cookie).Quantity.Should().Be(Balances.ItemLimit - 1);
    }

    #region Helpers

    private QuestBattle StartQuest(params QuestEnemy[] enemies) =>
        _player.StartQuest(new QuestStart(ChapterId, enemies, false), _masterDataProviderMock.Object, _randomProviderMock.Object, true, Defaults.UtcNow);

    private QuestFinishOutcome FinishQuest(long chapterId, bool isCleared, params QuestEnemyDefeat[] defeats) =>
        _player.FinishQuest(
            new QuestPlay(chapterId, isCleared, 1000, [], [], defeats),
            _masterDataProviderMock.Object,
            _equipmentLotteryServiceMock.Object,
            Defaults.RegisteredAt);

    #endregion
}
