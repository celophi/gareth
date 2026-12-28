using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record InventoryItemMasterInfo(long MasterItemId, int MaxLimit, ReleaseWindow Release);
