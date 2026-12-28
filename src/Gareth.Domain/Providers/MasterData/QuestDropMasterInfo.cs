namespace Gareth.Domain.Providers.MasterData;

public sealed record QuestDropMasterInfo(
    long MasterQuestDropId,
    long MasterQuestDropGroupId,
    int Group,
    int Rate,
    long MasterRewardGroupId);
