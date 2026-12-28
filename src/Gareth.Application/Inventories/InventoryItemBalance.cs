namespace Gareth.Application.Inventories;

public sealed record InventoryItemBalance(long MasterItemId, int Quantity, int Limit, bool IsOpen);
