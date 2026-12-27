namespace Gareth.Application.Inventories;

public sealed record UpgradeItemBalance(long MasterItemId, int Quantity, int Limit, bool IsOpen);
