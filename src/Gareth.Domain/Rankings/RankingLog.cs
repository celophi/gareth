using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Rankings;

public sealed class RankingLog(IEnumerable<RankingRecord> records)
{
    private readonly Dictionary<long, RankingRecord> _records = records.ToDictionary(record => record.MasterEventId);

    public static RankingLog Empty => new([]);

    public IReadOnlyList<RankingRecord> Records => [.. _records.Values.OrderBy(record => record.MasterEventId)];

    public RankingRecord RecordOf(long masterEventId) =>
        _records.TryGetValue(masterEventId, out var record) ? record : RankingRecord.Fresh(masterEventId);

    internal RankingSubmission Submit(long masterEventId, RankingRun run)
    {
        var record = RecordOf(masterEventId);
        var submission = new RankingSubmission(masterEventId, record.Best, run);
        _records[masterEventId] = record with { Best = submission.Best };

        return submission;
    }

    internal RankingRecord Report(long masterEventId, long targetUserId, DateTimeOffset now)
    {
        var record = RecordOf(masterEventId);
        if (record.ReportedUserIds.Contains(targetUserId))
        {
            throw new GameException(GameErrorType.RankingReportRepeated, $"Player {targetUserId} was already reported in event {masterEventId}.");
        }

        return Save(record with { ReportedUserIds = [.. record.ReportedUserIds, targetUserId], LastReportedAt = now });
    }

    internal RankingRecord MarkRewarded(long masterEventId) => Save(RecordOf(masterEventId) with { IsRewarded = true });

    private RankingRecord Save(RankingRecord record)
    {
        _records[record.MasterEventId] = record;

        return record;
    }
}
