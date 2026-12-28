using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Tests.Quests;

public class EventPointBonusTests
{
    private const long NormalPointId = 401020047;
    private const long HardPointId = 401020048;

    private readonly QuestChapterMasterInfo _chapter =
        new(210030008117, 200000030008, 10, 0, 0, 0, 0, 0, 0, 0) { EventPointId = NormalPointId, HardEventPointId = HardPointId };

    [Fact(DisplayName = "Event point bonus should add the clear rank's share and the bonus characters' share of the clear's event points")]
    public void Test1()
    {
        Given("a clear paying 150 event points, rank S at 20%, and bonus characters adding 150%");
        List<QuestRewardMasterInfo> clear = [new(1, 1, RewardType.Point, NormalPointId, 150), new(2, 1, RewardType.Item, 1010001, 3)];

        When("I work out the bonus");
        var bonus = EventPointBonus.Of(_chapter, 2000, 15000, clear, []);

        Then("I expect 30 for the rank and 225 for the characters, paid together as event points");
        bonus.RankNormal.Should().Be(30);
        bonus.CharacterNormal.Should().Be(225);
        bonus.RankHard.Should().Be(0);
        bonus.CharacterHard.Should().Be(0);
        bonus.Paid.Should().Equal(new QuestRewardMasterInfo(0, 0, RewardType.Point, NormalPointId, 255));
    }

    [Fact(DisplayName = "Event point bonus should add both shares to each event point drop, rounded down, and keep hard points apart")]
    public void Test2()
    {
        Given("hard event points from the clear, and two drops of 7 normal event points, with 20% and 50% rates");
        List<QuestRewardMasterInfo> clear = [new(1, 1, RewardType.Point, HardPointId, 40)];
        List<QuestRewardMasterInfo> drops = [new(3, 3, RewardType.Point, NormalPointId, 7), new(3, 3, RewardType.Point, NormalPointId, 7)];

        When("I work out the bonus");
        var bonus = EventPointBonus.Of(_chapter, 2000, 5000, clear, drops);

        Then("I expect 8 and 20 hard points for the clear, and 4 normal points for each drop");
        bonus.RankHard.Should().Be(8);
        bonus.CharacterHard.Should().Be(20);
        bonus.Paid.Should().Equal(
            new QuestRewardMasterInfo(0, 0, RewardType.Point, NormalPointId, 8),
            new QuestRewardMasterInfo(0, 0, RewardType.Point, HardPointId, 28));
    }

    [Fact(DisplayName = "Event point bonus should pay nothing for a quest whose episode has no event points")]
    public void Test3()
    {
        Given("a chapter of an episode without event points, and a clear paying points");
        var chapter = _chapter with { EventPointId = 0, HardEventPointId = 0 };

        When("I work out the bonus with high rates");
        var bonus = EventPointBonus.Of(chapter, 2000, 15000, [new(1, 1, RewardType.Point, 401010001, 100)], []);

        Then("I expect no bonus");
        bonus.Should().BeEquivalentTo(EventPointBonus.None);
    }
}
