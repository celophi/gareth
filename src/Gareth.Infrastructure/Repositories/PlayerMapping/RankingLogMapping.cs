using Gareth.Domain.Players;
using Gareth.Domain.Rankings;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class RankingLogMapping
{
    public static PlayerDataModel WithRankingLog(this PlayerDataModel data, Player player) => data with
    {
        Rankings = [.. player.RankingRecords.Select(record => new RankingDataModel
        {
            MasterEventId = record.MasterEventId,
            Best = record.Best is { } run ? RunDataOf(run) : null,
            ReportedUserIds = [.. record.ReportedUserIds],
            LastReportedAt = record.LastReportedAt?.ToUnixTimeSeconds(),
            IsRewarded = record.IsRewarded,
        })],
    };

    public static RankingLog RankingLogOf(PlayerDataModel data) => new(data.Rankings.Select(record => new RankingRecord(
        record.MasterEventId,
        record.Best is { } run ? RunOf(run) : null,
        record.ReportedUserIds,
        UnixTime.FromOrNull(record.LastReportedAt),
        record.IsRewarded)));

    private static RankingRunDataModel RunDataOf(RankingRun run) => new()
    {
        MasterQuestEpisodeId = run.MasterQuestEpisodeId,
        MasterQuestChapterId = run.MasterQuestChapterId,
        TotalScore = run.Score.TotalScore,
        ScorePoint = run.Score.ScorePoint,
        ClearBonusPoint = run.Score.ClearBonusPoint,
        TimeBonusPoint = run.Score.TimeBonusPoint,
        EnemyTotalDamage = run.Score.EnemyTotalDamage,
        CharacterTotalDamage = run.Score.CharacterTotalDamage,
        ClearTime = run.ClearTime,
        Party = [.. run.Party.Select(slot => new RankingSlotDataModel
        {
            MainCharacter = UnitDataOf(slot.MainCharacter),
            MainMemoryGem = UnitDataOf(slot.MainMemoryGem),
            SubCharacter = UnitDataOf(slot.SubCharacter),
            SubMemoryGem = UnitDataOf(slot.SubMemoryGem),
        })],
        AchievedAt = run.AchievedAt.ToUnixTimeSeconds(),
    };

    private static RankingRun RunOf(RankingRunDataModel run) => new(
        run.MasterQuestEpisodeId,
        run.MasterQuestChapterId,
        new RankingScore(
            run.TotalScore, run.ScorePoint, run.ClearBonusPoint, run.TimeBonusPoint, run.EnemyTotalDamage, run.CharacterTotalDamage),
        run.ClearTime,
        [.. run.Party.Select(slot => new RankingSlot(
            UnitOf(slot.MainCharacter), UnitOf(slot.MainMemoryGem), UnitOf(slot.SubCharacter), UnitOf(slot.SubMemoryGem)))],
        UnixTime.From(run.AchievedAt));

    private static RankingUnitDataModel UnitDataOf(RankingUnit unit) =>
        new() { MasterId = unit.MasterId, Rarity = unit.Rarity, Level = unit.Level };

    private static RankingUnit UnitOf(RankingUnitDataModel unit) => new(unit.MasterId, unit.Rarity, unit.Level);
}
