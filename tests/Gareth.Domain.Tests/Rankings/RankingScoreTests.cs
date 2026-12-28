using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Rankings;

namespace Gareth.Domain.Tests.Rankings;

public class RankingScoreTests
{
    private static readonly RankingScoreMasterInfo Chapter = new(210032001101, 2000, 20000, 120, 10000, 10000);

    [Fact(DisplayName = "Ranking score should keep a score the game data allows")]
    public void Test1()
    {
        Given("a score whose parts fit the chapter and add up to its total");
        var score = new RankingScore(23214, 18000, 2000, 3214, 90000, 1200);

        When("I bound it by the chapter");
        var bounded = score.BoundedBy(Chapter);

        Then("I expect it unchanged");
        bounded.Should().Be(score);
    }

    [Theory(DisplayName = "Ranking score should lower a part to what the chapter allows when ")]
    [InlineData("the clear bonus is above the chapter's", 99999, 3214, 18000, 90000, 2000, 3214, 18000)]
    [InlineData("the time bonus is above the chapter's", 2000, 99999, 18000, 90000, 2000, 20000, 18000)]
    [InlineData("the damage score is above the damage dealt", 2000, 3214, 500000, 90000, 2000, 3214, 90000)]
    public void Test2(string _, int clearBonus, int timeBonus, int scorePoint, int enemyDamage, int expectedClearBonus, int expectedTimeBonus, int expectedScorePoint)
    {
        Given("a score with an inflated part, and a total that adds up its parts");
        var score = new RankingScore(clearBonus + timeBonus + scorePoint, scorePoint, clearBonus, timeBonus, enemyDamage, 0);

        When("I bound it by the chapter");
        var bounded = score.BoundedBy(Chapter);

        Then("I expect the part lowered, and the total no more than the parts kept");
        bounded.ClearBonusPoint.Should().Be(expectedClearBonus);
        bounded.TimeBonusPoint.Should().Be(expectedTimeBonus);
        bounded.ScorePoint.Should().Be(expectedScorePoint);
        bounded.TotalScore.Should().Be(expectedClearBonus + expectedTimeBonus + expectedScorePoint);
    }

    [Fact(DisplayName = "Ranking score should lower the total to the sum of its parts when it is above them")]
    public void Test3()
    {
        Given("a total far above its parts");
        var score = new RankingScore(9999999, 18000, 2000, 3214, 90000, 1200);

        When("I bound it by the chapter");
        var bounded = score.BoundedBy(Chapter);

        Then("I expect the total to be the parts' sum");
        bounded.TotalScore.Should().Be(23214);
    }

    [Fact(DisplayName = "Ranking score should allow the larger of the chapter's two damage ratios")]
    public void Test4()
    {
        Given("a chapter whose damage counts five times, and a score of five times the damage dealt");
        var chapter = Chapter with { PlayerDamageRatio = 50000 };
        var score = new RankingScore(452000, 450000, 2000, 0, 90000, 0);

        When("I bound it by the chapter");
        var bounded = score.BoundedBy(chapter);

        Then("I expect it unchanged");
        bounded.Should().Be(score);
    }

    [Fact(DisplayName = "Ranking score should raise negative parts to 0, and keep the rest, when the chapter has no score row")]
    public void Test5()
    {
        Given("a score with negative parts and a huge total");
        var score = new RankingScore(9999999, -5, -1, -2, -3, -4);

        When("I bound it with no score row");
        var bounded = score.BoundedBy(null);

        Then("I expect nothing negative, and the total kept");
        bounded.Should().Be(new RankingScore(9999999, 0, 0, 0, 0, 0));
    }
}
