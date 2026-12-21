using Gareth.Domain.Players;
using Gareth.Domain.Rankings;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Tests.Unit.Domain;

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

    [Fact(DisplayName = "Ranking board should give a page of entries from an offset")]
    public void Test3()
    {
        Given("a board longer than a page");
        var board = RankingBoard.Of([.. Enumerable.Range(1, RankingBoard.PageSize + 5).Select(index => Entrant(1000000 + index, 100000 - index, Now))]);

        When("I read the first page, the second page and a negative offset");
        var first = board.Page(0);
        var second = board.Page(RankingBoard.PageSize);
        var negative = board.Page(-3);

        Then("I expect a full first page, the rest after the offset, and a negative offset read as zero");
        first.Should().HaveCount(RankingBoard.PageSize);
        second.Select(entry => entry.Rank).Should().Equal(101, 102, 103, 104, 105);
        negative[0].Rank.Should().Be(1);
    }

    [Fact(DisplayName = "Ranking log should keep the best run and say when a run beats it")]
    public void Test4()
    {
        Given("a log with a run of 500");
        var log = RankingLog.Empty;
        var first = log.Submit(EventId, Run(500));

        When("I submit a worse run, then a better one");
        var worse = log.Submit(EventId, Run(400));
        var better = log.Submit(EventId, Run(700));

        Then("I expect the first and last to be high scores, and the best kept");
        first.IsHighScoreUpdated.Should().BeTrue();
        worse.IsHighScoreUpdated.Should().BeFalse();
        worse.Best.Score.TotalScore.Should().Be(500);
        better.IsHighScoreUpdated.Should().BeTrue();
        better.BestBefore!.Score.TotalScore.Should().Be(500);
        log.RecordOf(EventId).Best!.Score.TotalScore.Should().Be(700);
        log.Records.Should().ContainSingle();
    }

    [Fact(DisplayName = "Ranking log should record a report once and refuse the same player again")]
    public void Test5()
    {
        Given("a log");
        var log = RankingLog.Empty;

        When("I report a player, then report them again");
        var record = log.Report(EventId, 1000001, Now);
        var again = () => log.Report(EventId, 1000001, Now);

        Then("I expect the first report kept and the second refused");
        record.ReportedUserIds.Should().Equal(1000001);
        record.LastReportedAt.Should().Be(Now);
        again.Should().Throw<GameException>().Which.ErrorType.Should().Be(GameErrorType.RankingReportRepeated);
    }

    [Fact(DisplayName = "Ranking log should remember that an event's reward was paid")]
    public void Test6()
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

    private static RankingRun Run(int totalScore, DateTimeOffset? achievedAt = null) =>
        new(EpisodeId, ChapterId, RankingScore.None with { TotalScore = totalScore }, 30, [], achievedAt ?? Now);

    private static RankingEntrant Entrant(long userId, int totalScore, DateTimeOffset achievedAt) =>
        new(userId, $"Player {userId}", UserRank.Starting, 0, Now, Run(totalScore, achievedAt));
}
