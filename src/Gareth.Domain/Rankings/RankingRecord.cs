namespace Gareth.Domain.Rankings;

public sealed record RankingRecord(
    long MasterEventId,
    RankingRun? Best,
    IReadOnlyList<long> ReportedUserIds,
    DateTimeOffset? LastReportedAt,
    bool IsRewarded)
{
    public static RankingRecord Fresh(long masterEventId) => new(masterEventId, null, [], null, false);
}
