using Gareth.Domain.Players;
using Gareth.Domain.Rankings;

namespace Gareth.Domain.Tests.Rankings;

public class RankingTests
{
    private const long EventId = 320000001001;
    private const long EpisodeId = 200000032001;
    private const long ChapterId = 210032001101;

    private static readonly DateTimeOffset Now = Defaults.UtcNow;

    [Fact(DisplayName = "Ranking board should rank the highest score first, the earlier run first on a tie, then the lower user id")]
    public void Test1()
    {
        Given("four entrants, two of them tied");
        RankingEntrant[] entrants =
        [
            Entrant(1000004, 500, Now),
            Entrant(1000002, 900, Now),
            Entrant(1000003, 900, Now.AddMinutes(-1)),
            Entrant(1000001, 500, Now),
        ];

        When("I build the board");
        var board = RankingBoard.Of(entrants);

        Then("I expect the ranks in order");
        board.Entries.Select(entry => (entry.Rank, entry.Entrant.UserId)).Should().Equal(
            (1, 1000003), (2, 1000002), (3, 1000001), (4, 1000004));
        board.RankOf(1000001).Should().Be(3);
        board.RankOf(9999999).Should().Be(0);
    }

    [Fact(DisplayName = "Ranking board should list the entrants just above and below a player, without the player")]
    public void Test2()
    {
        Given("five entrants");
        RankingEntrant[] entrants = [.. Enumerable.Range(1, 5).Select(index => Entrant(1000000 + index, 1000 - index, Now))];

        When("I build the board");
        var board = RankingBoard.Of(entrants);

        Then("I expect the neighbours of the third, the one under the first, and nobody for an outsider");
        board.Around(1000003).Select(entry => entry.Rank).Should().Equal(2, 4);
        board.Around(1000001).Select(entry => entry.Rank).Should().Equal(2);
        board.Around(9999999).Should().BeEmpty();
    }

    [Fact(DisplayName = "Ranking board should give a full first page from offset zero")]
    public void Test3()
    {
        Given("a board longer than a page");
        var board = LongBoard();

        When("I read the first page");
        var first = board.Page(0);

        Then("I expect a full first page");
        first.Should().HaveCount(RankingBoard.PageSize);
    }

    [Fact(DisplayName = "Ranking board should give the entries after the offset when reading the second page")]
    public void Test4()
    {
        Given("a board longer than a page");
        var board = LongBoard();

        When("I read the second page");
        var second = board.Page(RankingBoard.PageSize);

        Then("I expect the rest after the offset");
        second.Select(entry => entry.Rank).Should().Equal(101, 102, 103, 104, 105);
    }

    [Fact(DisplayName = "Ranking board should read a negative offset as zero")]
    public void Test5()
    {
        Given("a board longer than a page");
        var board = LongBoard();

        When("I read a page from a negative offset");
        var negative = board.Page(-3);

        Then("I expect the page to start at the first rank");
        negative[0].Rank.Should().Be(1);
    }

    [Fact(DisplayName = "Ranking log should keep the best run when a worse run is submitted")]
    public void Test6()
    {
        Given("a log with a run of 500");
        var log = RankingLog.Empty;
        var first = log.Submit(EventId, Run(500));

        When("I submit a worse run");
        var worse = log.Submit(EventId, Run(400));

        Then("I expect the first to be a high score, the worse one not, and the best kept");
        first.IsHighScoreUpdated.Should().BeTrue();
        worse.IsHighScoreUpdated.Should().BeFalse();
        worse.Best.Score.TotalScore.Should().Be(500);
    }

    [Fact(DisplayName = "Ranking log should say when a run beats the best, and keep it")]
    public void Test7()
    {
        Given("a log with a run of 500 and a worse one");
        var log = RankingLog.Empty;
        log.Submit(EventId, Run(500));
        log.Submit(EventId, Run(400));

        When("I submit a better run");
        var better = log.Submit(EventId, Run(700));

        Then("I expect it to be a high score, and the best kept");
        better.IsHighScoreUpdated.Should().BeTrue();
        better.BestBefore!.Score.TotalScore.Should().Be(500);
        log.RecordOf(EventId).Best!.Score.TotalScore.Should().Be(700);
        log.Records.Should().ContainSingle();
    }

    [Fact(DisplayName = "Ranking log should remember that an event's reward was paid")]
    public void Test8()
    {
        Given("a log with a run");
        var log = RankingLog.Empty;
        log.Submit(EventId, Run(500));

        When("I mark the reward paid");
        var record = log.MarkRewarded(EventId);

        Then("I expect the record rewarded and the run kept");
        record.IsRewarded.Should().BeTrue();
        record.Best.Should().NotBeNull();
    }

    private static RankingBoard LongBoard() =>
        RankingBoard.Of([.. Enumerable.Range(1, RankingBoard.PageSize + 5).Select(index => Entrant(1000000 + index, 100000 - index, Now))]);

    private static RankingRun Run(int totalScore, DateTimeOffset? achievedAt = null) =>
        new(EpisodeId, ChapterId, RankingScore.None with { TotalScore = totalScore }, 30, [], achievedAt ?? Now);

    private static RankingEntrant Entrant(long userId, int totalScore, DateTimeOffset achievedAt) =>
        new(userId, $"Player {userId}", UserRank.Starting, 0, Now, Run(totalScore, achievedAt));
}
