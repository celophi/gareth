using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, UpgradeItemRow> upgradeItemRows =
        Load("MasterCharacterExpItem.json", stream => ReadUpgradeItems(stream, "MasterCharacterExpItemId", id => id is >= 1020001 and <= 1020003), options.Directory)
            .Concat(Load("MasterEquipmentExpItem.json", stream => ReadUpgradeItems(stream, "MasterEquipmentExpItemId", id => id is >= 1050001 and <= 1050003), options.Directory))
            .Concat(Load("MasterMemoryGemExpItem.json", stream => ReadUpgradeItems(stream, "MasterMemoryGemExpItemId", id => id is >= 1030001 and <= 1030003), options.Directory))
            .Concat(Load("MasterStatusWaterItem.json", stream => ReadUpgradeItems(stream, "MasterStatusWaterItemId", id => id is >= 1120001 and <= 1120007), options.Directory))
            .Concat(Load("MasterCharacterAwakeItem.json", stream => ReadUpgradeItems(stream, "MasterCharacterAwakeItemId", id => id == 1070001), options.Directory))
            .Concat(Load("MasterManaBoardItem.json", stream => ReadUpgradeItems(stream, "MasterManaBoardItemId", IsElementalMetal), options.Directory))
            .ToDictionary();

    public IReadOnlyList<UpgradeItemMasterInfo> UpgradeItems =>
        [.. upgradeItemRows.Values.OrderBy(row => row.MasterItemId).Select(row => new UpgradeItemMasterInfo(
            row.MasterItemId,
            row.MaxLimit,
            ReleaseOf(row.ReleaseLabel)))];

    private static Dictionary<long, UpgradeItemRow> ReadUpgradeItems(
        Stream stream, string idColumn, Func<long, bool> allowed) =>
        JsonSerializer.Deserialize<List<JsonElement>>(stream, SerializationOptions)!
            .Select(row => new UpgradeItemRow(
                row.GetProperty(idColumn).GetInt64(),
                row.TryGetProperty("ReleaseLabel", out var release) ? release.GetString() : null,
                row.TryGetProperty("MaxLimit", out var limit) ? limit.GetInt32() : 0))
            .Where(row => allowed(row.MasterItemId) && row.MaxLimit > 0)
            .ToDictionary(row => row.MasterItemId);

    private static bool IsElementalMetal(long id) =>
        id is >= 1041001 and <= 1048003 && id % 1000 is >= 1 and <= 3;

    private sealed record UpgradeItemRow(long MasterItemId, string? ReleaseLabel, int MaxLimit);
}
