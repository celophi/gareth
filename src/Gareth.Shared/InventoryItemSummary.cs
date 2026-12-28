namespace Gareth.Shared;

public sealed record InventoryItemSummary(
    long MasterItemId,
    string Name,
    string Category,
    int Quantity,
    int MaxLimit,
    bool IsOpen);
