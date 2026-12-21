namespace Gareth.Domain.Rankings;

public sealed record RankingSubmission(long MasterEventId, RankingRun? BestBefore, RankingRun Run)
{
    public bool IsHighScoreUpdated => Run.Beats(BestBefore);

    public RankingRun Best => IsHighScoreUpdated ? Run : BestBefore!;
}
