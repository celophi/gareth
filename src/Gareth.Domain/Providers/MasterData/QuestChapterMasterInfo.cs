using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record QuestChapterMasterInfo(
    long MasterQuestChapterId,
    long MasterQuestEpisodeId,
    int ConsumeStamina,
    int RewardUserExp,
    int RewardUnitExp,
    int RewardGold,
    long FirstClearMasterRewardGroupId,
    long ClearMasterRewardGroupId,
    int MasterQuestMissionGroupId,
    long MasterQuestTimeRankId,
    int StaminaType = QuestChapterMasterInfo.NormalStaminaType)
{
    public bool CanContinue { get; init; }

    public int MaxContinueCount { get; init; }

    public int ContinueGemAmount { get; init; }

    public long MasterMemoryGemId { get; init; }

    public int EpisodeType { get; init; }

    public int ChapterNum { get; init; }

    public int Difficulty { get; init; }

    public ReleaseWindow Release { get; init; } = ReleaseWindow.Always;

    public long ChapterUnlockValue { get; init; }

    public long EventPointId { get; init; }

    public long HardEventPointId { get; init; }

    public bool CanMultiplay { get; init; }

    public int MultiPlayerCount { get; init; }

    public const int NormalStaminaType = 1;

    public const int EventStaminaType = 2;

    public bool UsesEventStamina => StaminaType == EventStaminaType;

    public bool IsAnotherSeasonOf(QuestChapterMasterInfo chapter) =>
        MasterQuestChapterId != chapter.MasterQuestChapterId
        && MasterQuestEpisodeId == chapter.MasterQuestEpisodeId
        && ChapterNum == chapter.ChapterNum
        && Difficulty == chapter.Difficulty;
}
