namespace Gareth.Domain.Providers;

public sealed record QuestChapterMasterInfo(
    long MasterQuestChapterId,
    long MasterQuestEpisodeId,
    int ConsumeStamina,
    int RewardUserExp,
    int RewardUnitExp,
    int RewardGold,
    long FirstClearMasterRewardGroupId,
    long ClearMasterRewardGroupId);
