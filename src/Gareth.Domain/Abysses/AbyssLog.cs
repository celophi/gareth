using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Abysses;

public sealed class AbyssLog(IEnumerable<AbyssRecord> records)
{
    private readonly Dictionary<long, AbyssRecord> _records = records.ToDictionary(record => record.MasterAbyssId);

    public static AbyssLog Empty => new([]);

    public IReadOnlyList<AbyssRecord> Records => [.. _records.Values];

    internal AbyssRecord RecordOf(AbyssMasterInfo abyss, DateTimeOffset now, GameRegion region) =>
        (_records.TryGetValue(abyss.MasterAbyssId, out var record) ? record : AbyssRecord.Fresh(abyss)).TicketOn(now, region);

    internal AbyssRecord Start(AbyssMasterInfo abyss, DateTimeOffset now, GameRegion region)
    {
        var record = RecordOf(abyss, now, region);
        if (record.IsChallenging)
        {
            return Save(record with { IsSectionStarted = true });
        }

        if (record.RemainingChallengeCount(abyss) <= 0)
        {
            throw new GameException(GameErrorType.AbyssNoChallengeLeft, $"No tries are left for abyss {abyss.MasterAbyssId} today.");
        }

        return Save(record with
        {
            IsChallenging = true,
            IsSectionStarted = true,
            StartedAt = now,
            ChallengeCount = record.ChallengeCount + 1,
            LastChallengedAt = now,
        });
    }

    internal AbyssRecord GiveUp(AbyssMasterInfo abyss, DateTimeOffset now, GameRegion region) =>
        Save(RecordOf(abyss, now, region).BackToCheckpoint());

    internal AbyssRecord Recover(AbyssMasterInfo abyss, int quantity, DateTimeOffset now, GameRegion region)
    {
        var record = RecordOf(abyss, now, region);
        if (quantity <= 0 || record.DailyRecoveryChallengeCount + quantity > abyss.MaxRecoveryChallengeCount)
        {
            throw new GameException(
                GameErrorType.AbyssRecoveryLimit,
                $"{quantity} more tries would pass today's limit of {abyss.MaxRecoveryChallengeCount} for abyss {abyss.MasterAbyssId}.");
        }

        return Save(record with
        {
            RecoveryChallengeCount = record.RecoveryChallengeCount + quantity,
            DailyRecoveryChallengeCount = record.DailyRecoveryChallengeCount + quantity,
            LastRecoveredAt = now,
        });
    }

    internal AbyssRecord Finish(
        AbyssMasterInfo abyss,
        QuestChapterMasterInfo chapter,
        QuestPlay play,
        IEnumerable<QuestPartyMember> members,
        DateTimeOffset now,
        GameRegion region)
    {
        var record = RecordOf(abyss, now, region).Using(members);
        if (!play.IsCleared)
        {
            return Save(record with
            {
                IsChallenging = false,
                IsSectionStarted = true,
                BossDamage = play.BossDamage > 0 ? play.BossDamage : record.BossDamage,
                QuestStage = play.QuestStage > 0 ? play.QuestStage : record.QuestStage,
            });
        }

        var cleared = record with
        {
            IsSectionStarted = true,
            BossDamage = 0,
            QuestStage = AbyssRecord.FirstQuestStage,
            CursorMasterQuestChapterId = chapter.MasterQuestChapterId,
            MaxMasterQuestChapterId = Math.Max(record.MaxMasterQuestChapterId, chapter.MasterQuestChapterId),
        };
        var isCheckpoint = chapter.ChapterNum % abyss.FloorsPerSection == 0;

        return Save(isCheckpoint
            ? (cleared with
            {
                CheckpointMasterQuestChapterId = chapter.MasterQuestChapterId,
                ClearedSectionQuestNumber = record.ClearedSectionQuestNumber + 1,
            }).BackToCheckpoint() with
            {
                IsChallenging = chapter.ChapterNum < abyss.TopFloorNumber,
                MaxMasterQuestChapterId = cleared.MaxMasterQuestChapterId,
            }
            : cleared);
    }

    private AbyssRecord Save(AbyssRecord record)
    {
        _records[record.MasterAbyssId] = record;

        return record;
    }
}
