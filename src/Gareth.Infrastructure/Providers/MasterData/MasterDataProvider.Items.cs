using System.Text.Json;
using Gareth.Domain.Providers.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private const long EventPointTraders = 41000040;
    private const long ShopsPerKind = 1000;

    private readonly Dictionary<long, int> itemPrices = ItemTables
        .SelectMany(table => Load($"{table}.json", stream => ReadItemPrices(stream, $"{table}Id"), options.Directory))
        .ToDictionary();
    private readonly Dictionary<long, ExchangeItemMasterInfo> exchangeItems = Load("MasterExchangeItem.json", ReadExchangeItems, options.Directory);
    private readonly Dictionary<long, List<string?>> eventPointTraderReleases = Load("MasterExchangeItem.json", ReadEventPointTraderReleases, options.Directory);

    public int ItemPriceOf(long masterItemId) => itemPrices.GetValueOrDefault(masterItemId);

    public ExchangeItemMasterInfo? FindExchangeItem(long masterExchangeItemId) => exchangeItems.GetValueOrDefault(masterExchangeItemId);

    public IReadOnlyList<EventPointMasterInfo> EventPoints =>
        [.. eventPointTraderReleases.OrderBy(point => point.Key).Select(point => new EventPointMasterInfo(point.Key, [.. point.Value.Select(ReleaseOf)]))];

    private static readonly string[] ItemTables =
    [
        "MasterBattleItem",
        "MasterBoostItem",
        "MasterCharacterAwakeItem",
        "MasterCharacterExpItem",
        "MasterEquipmentExpItem",
        "MasterManaBoardItem",
        "MasterMemoryGemExpItem",
        "MasterStaminaItem",
    ];

    private static Dictionary<long, ExchangeItemMasterInfo> ReadExchangeItems(Stream stream) =>
        JsonSerializer.Deserialize<List<ExchangeItemRow>>(stream, SerializationOptions)!
            .ToDictionary(row => row.MasterExchangeItemId, row => new ExchangeItemMasterInfo(
                row.MasterExchangeItemId,
                row.ExchangeConsumeType,
                row.ExchangeComsumeItemId,
                row.ExchangeAmount,
                row.MasterRewardGroupId,
                row.ExchangeLimitCount,
                row.ExchangeResetType,
                row.UnlockTargetMasterExchangeItemId));

    private static Dictionary<long, List<string?>> ReadEventPointTraderReleases(Stream stream) =>
        JsonSerializer.Deserialize<List<ExchangeItemRow>>(stream, SerializationOptions)!
            .Where(row => row.ExchangeConsumeType == ExchangeItemMasterInfo.PointConsumeType && row.MasterExchangeShopId / ShopsPerKind == EventPointTraders)
            .GroupBy(row => row.ExchangeComsumeItemId)
            .ToDictionary(point => point.Key, point => point.Select(row => row.ReleaseLabel).Distinct().ToList());

    private static Dictionary<long, int> ReadItemPrices(Stream stream, string idColumn) => ReadItemColumn(stream, idColumn, "Price");

    private sealed record ExchangeItemRow
    {
        public string? ReleaseLabel { get; init; }

        public long MasterExchangeItemId { get; init; }

        public long MasterExchangeShopId { get; init; }

        public int ExchangeConsumeType { get; init; }

        public long ExchangeComsumeItemId { get; init; }

        public int ExchangeAmount { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int ExchangeLimitCount { get; init; }

        public int ExchangeResetType { get; init; }

        public long UnlockTargetMasterExchangeItemId { get; init; }
    }
}
