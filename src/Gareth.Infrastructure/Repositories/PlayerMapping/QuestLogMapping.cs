using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories.PlayerMapping;

internal static class QuestLogMapping
{
    public static PlayerDataModel WithQuestLog(this PlayerDataModel data, Player player) => data with
    {
        QuestChapters = [.. player.QuestChapters.Select(chapter => new QuestChapterDataModel
        {
            MasterQuestChapterId = chapter.MasterQuestChapterId,
            PlayCount = chapter.PlayCount,
            ClearCount = chapter.ClearCount,
            ClearTime = chapter.ClearTime,
            TreasureChestIds = [.. chapter.MasterTreasureChestIds],
            ClearedMissionIds = [.. chapter.ClearedMasterQuestMissionIds],
        })],
        QuestBattle = player.QuestBattle is not { } battle ? null : new QuestBattleDataModel
        {
            MasterQuestChapterId = battle.MasterQuestChapterId,
            Enemies = [.. battle.Enemies.Select(enemy => new QuestEnemyDropsDataModel
            {
                EnemyId = enemy.EnemyId,
                MasterQuestDropIds = [.. enemy.MasterQuestDropIds],
            })],
            ContinueCount = battle.ContinueCount,
        },
        LastPaidQuestDrops = player.LastPaidQuestDrops is not { } paid ? null : new PaidQuestDropsDataModel
        {
            MasterQuestChapterId = paid.MasterQuestChapterId,
            MasterQuestDropIds = [.. paid.MasterQuestDropIds],
        },
    };

    public static QuestLog QuestLogOf(PlayerDataModel data) => new(
        data.QuestChapters.Select(chapter => new QuestChapterRecord(
            chapter.MasterQuestChapterId,
            chapter.PlayCount,
            chapter.ClearCount,
            chapter.ClearTime,
            chapter.ClearedMissionIds,
            chapter.TreasureChestIds)),
        data.QuestBattle is null ? null : new QuestBattle(
            data.QuestBattle.MasterQuestChapterId,
            [.. data.QuestBattle.Enemies.Select(enemy => new QuestEnemyDrops(enemy.EnemyId, enemy.MasterQuestDropIds))],
            data.QuestBattle.ContinueCount),
        data.LastPaidQuestDrops is null
            ? null
            : new PaidQuestDrops(data.LastPaidQuestDrops.MasterQuestChapterId, data.LastPaidQuestDrops.MasterQuestDropIds));
}
