namespace Gareth.Domain.Providers.MasterData;

public sealed record LinkLevelMasterInfo(long MasterIdentityId, int Level, int RequiredExp, long MasterRewardGroupId);
