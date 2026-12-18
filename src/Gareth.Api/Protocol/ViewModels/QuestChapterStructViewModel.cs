using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record QuestChapterStructViewModel(
    long MasterQuestChapterId,
    long MasterQuestEpisodeId,
    IReadOnlyList<long> ClearedMasterQuestMissionIds,
    IReadOnlyList<long> MasterTreasureChestIds,
    int PlayCount,
    int ClearCount,
    int ClearTime,
    long ExpiredAt)
{
    public static QuestChapterStructViewModel From(QuestChapterView chapter) => new(
        chapter.MasterQuestChapterId,
        chapter.MasterQuestEpisodeId,
        chapter.ClearedMasterQuestMissionIds,
        chapter.MasterTreasureChestIds,
        chapter.PlayCount,
        chapter.ClearCount,
        chapter.ClearTime,
        chapter.ExpiredAt);
}
