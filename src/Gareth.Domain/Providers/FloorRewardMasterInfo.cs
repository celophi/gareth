using Gareth.Domain.SharedKernel;
namespace Gareth.Domain.Providers;

public sealed record FloorRewardMasterInfo(long Id, long MasterRewardGroupId, int TargetFloor, ReleaseWindow Release);
