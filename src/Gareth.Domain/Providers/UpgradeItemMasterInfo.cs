using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers;

public sealed record UpgradeItemMasterInfo(long MasterItemId, int MaxLimit, ReleaseWindow Release);
