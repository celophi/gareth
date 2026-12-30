using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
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
            CoopClearCount = chapter.CoopClearCount,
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
            PartyId = battle.PartyId,
            BoostItemIds = [.. battle.BoostItemIds],
            Roster = [.. battle.Roster.Select(enemy => new QuestEnemyDataModel
            {
                EnemyId = enemy.EnemyId,
                MasterEnemyId = enemy.MasterEnemyId,
                MasterQuestDropGroupId = enemy.MasterQuestDropGroupId,
                IsRandom = enemy.IsRandom,
                AppearCount = enemy.AppearCount,
            })],
            Helpers = [.. battle.Helpers.Select(helper => new QuestHelperDataModel
            {
                Friend = helper.Friend.Value,
                Attribute = helper.Attribute,
            })],
            CoopRoomId = battle.CoopRoomId.Length > 0 ? battle.CoopRoomId : null,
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
            chapter.TreasureChestIds)
        {
            CoopClearCount = chapter.CoopClearCount,
        }),
        data.QuestBattle is null ? null : new QuestBattle(
            data.QuestBattle.MasterQuestChapterId,
            [.. data.QuestBattle.Enemies.Select(enemy => new QuestEnemyDrops(enemy.EnemyId, enemy.MasterQuestDropIds))],
            data.QuestBattle.ContinueCount)
        {
            PartyId = data.QuestBattle.PartyId,
            BoostItemIds = data.QuestBattle.BoostItemIds,
            Roster = [.. data.QuestBattle.Roster.Select(enemy => new QuestEnemy(
                enemy.EnemyId, enemy.MasterQuestDropGroupId, enemy.MasterEnemyId, enemy.IsRandom, enemy.AppearCount))],
            Helpers = [.. data.QuestBattle.Helpers.Select(helper => new QuestHelper(AccountNumber.From(helper.Friend), helper.Attribute))],
            CoopRoomId = data.QuestBattle.CoopRoomId ?? string.Empty,
        },
        data.LastPaidQuestDrops is null
            ? null
            : new PaidQuestDrops(data.LastPaidQuestDrops.MasterQuestChapterId, data.LastPaidQuestDrops.MasterQuestDropIds));
}
