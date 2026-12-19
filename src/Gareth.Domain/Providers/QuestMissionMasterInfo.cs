namespace Gareth.Domain.Providers;

public sealed record QuestMissionMasterInfo(
    long MasterQuestMissionId,
    int MissionType,
    int RequiredValue,
    long MasterRewardGroupId);
