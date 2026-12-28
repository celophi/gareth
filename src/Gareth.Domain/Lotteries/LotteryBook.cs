using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Lotteries;

public sealed class LotteryBook(IEnumerable<LotteryRecord> records)
{
    public const long TutorialLotteryId = 6002000101;

    private readonly Dictionary<long, LotteryRecord> _records = records.ToDictionary(lottery => lottery.MasterLotteryId);

    internal static LotteryBook StartingAt(DateTimeOffset at) => new([new LotteryRecord(TutorialLotteryId, 0, at, at)]);

    public IReadOnlyCollection<LotteryRecord> Records => _records.Values;

    public bool HasConfirmedTutorial => Of(TutorialLotteryId) is { DrawCount: > 0 };

    internal LotteryRecord? Of(long masterLotteryId) => _records.GetValueOrDefault(masterLotteryId);

    internal void RestoreTutorial(bool wasDrawn, DateTimeOffset registeredAt)
    {
        if (_records.ContainsKey(TutorialLotteryId))
        {
            return;
        }

        var drawCount = wasDrawn ? 1 : 0;
        _records[TutorialLotteryId] = new LotteryRecord(TutorialLotteryId, drawCount, registeredAt, registeredAt, drawCount);
    }

    internal int NextStepOf(LotteryMasterInfo lottery, IReadOnlyList<LotteryStepMasterInfo> steps)
    {
        if (Of(lottery.MasterLotteryId)?.HasReachedLimit(lottery.LimitDrawCount) == true)
        {
            throw new GameException(
                GameErrorType.LotteryLimitReached,
                $"Lottery {lottery.MasterLotteryId} allows {lottery.LimitDrawCount} draws.");
        }

        return steps.Count == 0 ? 0 : LotterySteps.After(Of(lottery.MasterLotteryId)?.Step ?? 0, steps);
    }

    internal LotteryRecord ConfirmTutorial(long masterLotteryId, DateTimeOffset at, GameRegion region)
    {
        if (!_records.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        if (record.DrawCount == 0)
        {
            _records[masterLotteryId] = record.DrawnAt(at, region);
        }

        return _records[masterLotteryId];
    }

    internal LotteryRecord RecordDraw(long masterLotteryId, DateTimeOffset at, int step, int points, GameRegion region)
    {
        if (!_records.TryGetValue(masterLotteryId, out var record))
        {
            record = new LotteryRecord(masterLotteryId, 0, at, at);
        }

        var rerollable = masterLotteryId == TutorialLotteryId && record.DrawCount == 0;

        _records[masterLotteryId] = rerollable ? record : record.DrawnAt(at, region).AdvancedTo(step, points);

        return _records[masterLotteryId];
    }
}
