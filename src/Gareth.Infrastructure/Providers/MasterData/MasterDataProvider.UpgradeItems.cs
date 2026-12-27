using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, UpgradeItemRow> upgradeItemRows =
        Load("MasterCharacterExpItem.json", stream => ReadUpgradeItems(stream, "MasterCharacterExpItemId"), options.Directory)
            .Concat(Load("MasterEquipmentExpItem.json", stream => ReadUpgradeItems(stream, "MasterEquipmentExpItemId"), options.Directory))
            .Concat(Load("MasterMemoryGemExpItem.json", stream => ReadUpgradeItems(stream, "MasterMemoryGemExpItemId"), options.Directory))
            .Concat(Load("MasterStatusWaterItem.json", stream => ReadUpgradeItems(stream, "MasterStatusWaterItemId"), options.Directory))
            .Concat(Load("MasterCharacterAwakeItem.json", stream => ReadUpgradeItems(stream, "MasterCharacterAwakeItemId"), options.Directory))
            .Concat(Load("MasterManaBoardItem.json", stream => ReadUpgradeItems(stream, "MasterManaBoardItemId"), options.Directory))
            .ToDictionary();

    public IReadOnlyList<UpgradeItemMasterInfo> UpgradeItems =>
        [.. upgradeItemRows.Values.OrderBy(row => row.MasterItemId).Select(row => new UpgradeItemMasterInfo(
            row.MasterItemId,
            row.MaxLimit,
            ReleaseOf(row.ReleaseLabel)))];

    private static Dictionary<long, UpgradeItemRow> ReadUpgradeItems(Stream stream, string idColumn) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .Select(row => new UpgradeItemRow(
                row.GetProperty(idColumn).GetInt64(),
                row.TryGetProperty("ReleaseLabel", out var release) ? release.GetString() : null,
                row.TryGetProperty("MaxLimit", out var limit) ? limit.GetInt32() : 0))
            .Where(row => row.MaxLimit > 0)
            .ToDictionary(row => row.MasterItemId);

    private sealed record UpgradeItemRow(long MasterItemId, string? ReleaseLabel, int MaxLimit);
}
