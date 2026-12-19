namespace Gareth.Domain.Providers;

public sealed record QuestDropMasterInfo(
    long MasterQuestDropId,
    long MasterQuestDropGroupId,
    int Group,
    int Rate,
    long MasterRewardGroupId);
