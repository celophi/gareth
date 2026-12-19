namespace Gareth.Domain.Providers;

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
    public const int NormalStaminaType = 1;

    public const int EventStaminaType = 2;

    public bool UsesEventStamina => StaminaType == EventStaminaType;
}
