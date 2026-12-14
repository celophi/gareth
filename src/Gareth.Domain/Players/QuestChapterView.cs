
namespace Gareth.Domain.Players;

public sealed record QuestChapterView(
    long MasterQuestChapterId,
    long MasterQuestEpisodeId,
    IReadOnlyList<long> ClearedMasterQuestMissionIds,
    IReadOnlyList<long> MasterTreasureChestIds,
    int PlayCount,
    int ClearCount,
    int ClearTime,
    long ExpiredAt);
