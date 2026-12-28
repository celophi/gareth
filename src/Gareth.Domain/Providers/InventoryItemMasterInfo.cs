using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers;

public sealed record InventoryItemMasterInfo(long MasterItemId, int MaxLimit, ReleaseWindow Release);
