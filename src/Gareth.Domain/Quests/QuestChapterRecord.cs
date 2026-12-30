using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Quests;

public sealed record QuestChapterRecord(
    long MasterQuestChapterId,
    int PlayCount,
    int ClearCount,
    int ClearTime,
    IReadOnlyList<long> ClearedMasterQuestMissionIds,
    IReadOnlyList<long> MasterTreasureChestIds)
{
    public const long NeverExpires = 0;

    public QuestChapterRecord(long masterQuestChapterId, int playCount, int clearCount, int clearTime)
        : this(masterQuestChapterId, playCount, clearCount, clearTime, [], [])
    {
    }

    public int CoopClearCount { get; init; }

    public int SoloClearCount => ClearCount - CoopClearCount;

    public static QuestChapterRecord Unplayed(long masterQuestChapterId) =>
        new(masterQuestChapterId, 0, 0, 0);

    public QuestChapterRecord Played(bool cleared, bool isCoop, int clearTime) => this with
    {
        PlayCount = PlayCount + 1,
        ClearCount = cleared ? ClearCount + 1 : ClearCount,
        CoopClearCount = cleared && isCoop ? CoopClearCount + 1 : CoopClearCount,
        ClearTime = BestClearTime(cleared, clearTime),
    };

    public QuestChapterView ToView(QuestChapterMasterInfo masterInfo) => new(
        MasterQuestChapterId,
        masterInfo.MasterQuestEpisodeId,
        ClearedMasterQuestMissionIds,
        MasterTreasureChestIds,
        PlayCount,
        ClearCount,
        ClearTime,
        NeverExpires);

    private int BestClearTime(bool cleared, int clearTime) =>
        cleared && (ClearTime == 0 || clearTime < ClearTime) ? clearTime : ClearTime;
}
