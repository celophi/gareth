using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;

namespace Gareth.Domain.Tests.Quests;

public class QuestDropRollTests
{
    private readonly Mock<IRandomProvider> _randomProviderMock = new();
    private readonly List<int> _drawRanges = [];
    private int _draw;

    public QuestDropRollTests() =>
        _randomProviderMock
            .Setup(a => a.NextInt(It.IsAny<int>()))
            .Returns((int maxExclusive) =>
            {
                _drawRanges.Add(maxExclusive);
                return _draw;
            });

    [Theory(DisplayName = "Quest drop roll should draw out of 10000, or out of the total when it is higher, and pick the row the draw falls in, when the rows ")]
    [InlineData("add up to exactly 10000, at the start of the first row", new[] { 6000, 4000 }, 0, 10000, 1)]
    [InlineData("add up to exactly 10000, at the end of the first row", new[] { 6000, 4000 }, 5999, 10000, 1)]
    [InlineData("add up to exactly 10000, at the start of the second row", new[] { 6000, 4000 }, 6000, 10000, 2)]
    [InlineData("add up to exactly 10000, at the very end", new[] { 6000, 4000 }, 9999, 10000, 2)]
    [InlineData("add up to less than 10000, at the end of the last row", new[] { 2000, 500 }, 2499, 10000, 2)]
    [InlineData("add up to less than 10000, just past the last row", new[] { 2000, 500 }, 2500, 10000, 0)]
    [InlineData("add up to less than 10000, at the very end", new[] { 2000, 500 }, 9999, 10000, 0)]
    [InlineData("add up to more than 10000, at the very end", new[] { 6000, 6000 }, 11999, 12000, 2)]
    [InlineData("start with a rate of 0, at the very start", new[] { 0, 10000 }, 0, 10000, 2)]
    [InlineData("all have a rate of 0", new[] { 0, 0 }, 0, 10000, 0)]
    public void Test1(string _, int[] rates, int draw, int expectedRange, int expectedRow)
    {
        Given("one roll with the rows' rates, and the draw");
        _draw = draw;
        var rows = rates.Select((rate, index) => new QuestDropMasterInfo(index + 1, 7, 1, rate, 0)).ToList();

        When("I roll");
        var drops = QuestDropRoll.Roll(rows, QuestCampaignMasterInfo.FullRatio, _randomProviderMock.Object);

        Then("I expect one draw over the range, and the row it falls in, or none");
        _drawRanges.Should().Equal(expectedRange);
        drops.Select(drop => drop.MasterQuestDropId).Should().Equal(expectedRow == 0 ? [] : [(long)expectedRow]);
    }

    [Fact(DisplayName = "Quest drop roll should roll each group of rows on its own, so one enemy can drop from several groups")]
    public void Test2()
    {
        Given("two groups, each certain to drop, and one that never drops");
        List<QuestDropMasterInfo> rows =
        [
            new(1, 7, 1, 5000, 0),
            new(2, 7, 2, 10000, 0),
            new(3, 7, 1, 5000, 0),
            new(4, 7, 3, 0, 0),
        ];
        _draw = 9999;

        When("I roll");
        var drops = QuestDropRoll.Roll(rows, QuestCampaignMasterInfo.FullRatio, _randomProviderMock.Object);

        Then("I expect one draw for each group, and one drop from each group that has a chance");
        _drawRanges.Should().Equal(10000, 10000, 10000);
        drops.Select(drop => drop.MasterQuestDropId).Should().Equal(3, 2);
    }

    [Fact(DisplayName = "Quest drop roll should drop nothing and not draw when there are no rows")]
    public void Test3()
    {
        When("I roll no rows");
        var drops = QuestDropRoll.Roll([], 15000, _randomProviderMock.Object);

        Then("I expect no drops and no draw");
        drops.Should().BeEmpty();
        _drawRanges.Should().BeEmpty();
    }

    [Fact(DisplayName = "Quest drop roll should roll each group twice when a campaign doubles the drop trials")]
    public void Test4()
    {
        Given("one group certain to drop, and a campaign trial ratio of 20000");
        List<QuestDropMasterInfo> rows = [new(1, 7, 1, 10000, 0)];

        When("I roll");
        var drops = QuestDropRoll.Roll(rows, 20000, _randomProviderMock.Object);

        Then("I expect two draws for the group and two drops");
        _drawRanges.Should().Equal(10000, 10000);
        drops.Select(drop => drop.MasterQuestDropId).Should().Equal(1, 1);
    }

    [Theory(DisplayName = "Quest drop roll should add a trial for part of a ratio by chance, when the chance draw ")]
    [InlineData("falls inside the part", 4999, 2)]
    [InlineData("falls outside the part", 5000, 1)]
    public void Test5(string _, int draw, int expectedDrops)
    {
        Given("one group certain to drop, and a campaign trial ratio of 15000");
        _draw = draw;
        List<QuestDropMasterInfo> rows = [new(1, 7, 1, 10000, 0)];

        When("I roll");
        var drops = QuestDropRoll.Roll(rows, 15000, _randomProviderMock.Object);

        Then("I expect a chance draw first, then a draw for each trial");
        _drawRanges.Should().Equal([.. Enumerable.Repeat(10000, expectedDrops + 1)]);
        drops.Should().HaveCount(expectedDrops);
    }
}
