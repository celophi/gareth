using Gareth.Domain.Missions;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Tests.Missions;

public class MissionLevelsTests
{
    private const long RewardGroupId = 420021001000;

    private static readonly IReadOnlyList<MissionAchievementMasterInfo> Achievements =
    [
        new(1, 1, 0, RewardGroupId),
        new(2, 301, 10, RewardGroupId),
        new(302, 1_200_000, 10, RewardGroupId),
    ];

    [Theory(DisplayName = "Mission levels should give level ")]
    [InlineData("1 at 0 points", 0, 1)]
    [InlineData("1 at 9 points", 9, 1)]
    [InlineData("2 at 10 points", 10, 2)]
    [InlineData("301 at 3,000 points", 3000, 301)]
    [InlineData("302 at 3,010 points, past the end of the first row", 3010, 302)]
    public void Test1(string _, long points, int expectedLevel)
    {
        When("I work out the level");
        var level = MissionLevels.LevelOf(points, Achievements);

        Then("I expect the level");
        level.Should().Be(expectedLevel);
    }

    [Fact(DisplayName = "Mission levels should give level 1 when the game data has no levels")]
    public void Test2()
    {
        When("I work out the level of many points with no rows");
        var level = MissionLevels.LevelOf(500, []);

        Then("I expect level 1");
        level.Should().Be(1);
    }

    [Fact(DisplayName = "Mission levels should give one reward group for each level gained")]
    public void Test3()
    {
        When("I go from level 1 to level 3");
        var groups = MissionLevels.RewardGroupsBetween(1, 3, Achievements);

        Then("I expect two rewards, and none when no level is gained");
        groups.Should().Equal(RewardGroupId, RewardGroupId);
        MissionLevels.RewardGroupsBetween(3, 3, Achievements).Should().BeEmpty();
    }

    [Theory(DisplayName = "Bingo lines should count ")]
    [InlineData("no line for an empty sheet", new int[0], 0)]
    [InlineData("a row", new[] { 1, 2, 3 }, 1)]
    [InlineData("a column", new[] { 2, 5, 8 }, 1)]
    [InlineData("both diagonals", new[] { 1, 3, 5, 7, 9 }, 2)]
    [InlineData("all eight lines for a full sheet", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 8)]
    public void Test4(string _, int[] positions, int expectedLines)
    {
        When("I count the lines of the received cells");
        var lines = BingoLines.CountOf(positions.ToHashSet());

        Then("I expect the lines");
        lines.Should().Be(expectedLines);
    }
}
