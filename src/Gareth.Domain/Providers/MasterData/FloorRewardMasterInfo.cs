using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers.MasterData;

public sealed record FloorRewardMasterInfo(long Id, long MasterRewardGroupId, int TargetFloor, ReleaseWindow Release);
