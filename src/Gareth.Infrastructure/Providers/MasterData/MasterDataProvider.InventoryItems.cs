using System.Text.Json;
using Gareth.Domain.Inventories;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, InventoryItemRow> inventoryItemRows =
        Load("MasterCharacterExpItem.json", stream => ReadInventoryItems(stream, "MasterCharacterExpItemId"), options.Directory)
            .Concat(Load("MasterEquipmentExpItem.json", stream => ReadInventoryItems(stream, "MasterEquipmentExpItemId"), options.Directory))
            .Concat(Load("MasterMemoryGemExpItem.json", stream => ReadInventoryItems(stream, "MasterMemoryGemExpItemId"), options.Directory))
            .Concat(Load("MasterBoostItem.json", stream => ReadInventoryItems(stream, "MasterBoostItemId"), options.Directory))
            .Concat(Load("MasterStatusWaterItem.json", stream => ReadInventoryItems(stream, "MasterStatusWaterItemId"), options.Directory))
            .Concat(Load("MasterCharacterAwakeItem.json", stream => ReadInventoryItems(stream, "MasterCharacterAwakeItemId"), options.Directory))
            .Concat(Load("MasterManaBoardItem.json", stream => ReadInventoryItems(stream, "MasterManaBoardItemId"), options.Directory))
            .Concat(Load("MasterStaminaItem.json", stream => ReadInventoryItems(stream, "MasterStaminaItemId"), options.Directory))
            .Concat(Load("MasterLottery.json", ReadHarvestTickets, options.Directory))
            .ToDictionary();

    private readonly Dictionary<long, BoostItemMasterInfo> boostItems = Load("MasterBoostItem.json", ReadBoostItems, options.Directory);

    public BoostItemMasterInfo? FindBoostItem(long masterItemId) => boostItems.GetValueOrDefault(masterItemId);

    public IReadOnlyList<InventoryItemMasterInfo> InventoryItems =>
        [.. inventoryItemRows.Values.OrderBy(row => row.MasterItemId).Select(row => new InventoryItemMasterInfo(
            row.MasterItemId,
            row.MaxLimit,
            ReleaseOf(row.ReleaseLabel)))];

    private static Dictionary<long, InventoryItemRow> ReadInventoryItems(Stream stream, string idColumn) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .Select(row => new InventoryItemRow(
                row.GetProperty(idColumn).GetInt64(),
                row.TryGetProperty("ReleaseLabel", out var release) ? release.GetString() : null,
                row.TryGetProperty("MaxLimit", out var limit) ? limit.GetInt32() : 0))
            .Where(row => row.MaxLimit > 0)
            .ToDictionary(row => row.MasterItemId);

    private static Dictionary<long, BoostItemMasterInfo> ReadBoostItems(Stream stream) =>
        JsonSerializer.Deserialize<List<BoostItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterBoostItemId, row => new BoostItemMasterInfo(row.MasterBoostItemId, (BoostType)row.BoostType, row.BoostRatio));

    private static Dictionary<long, InventoryItemRow> ReadHarvestTickets(Stream stream) =>
        JsonSerializer.Deserialize<List<HarvestTicketRow>>(stream, SerializationOptions)!
            .Where(row => row.ConsumeItemId != 0 && row.TicketCost > 0)
            .DistinctBy(row => row.ConsumeItemId)
            .ToDictionary(row => row.ConsumeItemId, row => new InventoryItemRow(row.ConsumeItemId, row.ReleaseLabel, Balances.ItemLimit));

    private sealed record BoostItemRow(long MasterBoostItemId, int BoostType, int BoostRatio);

    private sealed record HarvestTicketRow(long ConsumeItemId, int TicketCost, string? ReleaseLabel);

    private sealed record InventoryItemRow(long MasterItemId, string? ReleaseLabel, int MaxLimit);
}
