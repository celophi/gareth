using Gareth.Application.Quests;

namespace Gareth.Api.Quests;

public sealed record QuestStatusStructViewModel(
    long MasterQuestChapterId,
    long MasterQuestEpisodeId,
    int PartyId,
    IReadOnlyList<long> BoostItemIds,
    int ContinueCount,
    IReadOnlyList<QuestEnemyStructViewModel> Enemies,
    IReadOnlyList<QuestFriendSupporterStructViewModel> FriendSupporters,
    string QuestMultiRoomId,
    string AssetHash)
{
    public static QuestStatusStructViewModel From(ResumableQuest quest, string? assetHash) => new(
        quest.Battle.MasterQuestChapterId,
        quest.MasterQuestEpisodeId,
        quest.Battle.PartyId,
        quest.Battle.BoostItemIds,
        quest.Battle.ContinueCount,
        [.. quest.Battle.Roster.Select(enemy => QuestEnemyStructViewModel.From(enemy, quest.Battle.DropsOf(enemy.EnemyId)))],
        [.. quest.Helpers.Select(QuestFriendSupporterStructViewModel.From)],
        string.Empty,
        assetHash ?? string.Empty);
}
