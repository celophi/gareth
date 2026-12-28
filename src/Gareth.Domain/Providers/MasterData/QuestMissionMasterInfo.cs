namespace Gareth.Domain.Providers.MasterData;

public sealed record QuestMissionMasterInfo(
    long MasterQuestMissionId,
    int MissionType,
    int RequiredValue,
    long MasterRewardGroupId);
