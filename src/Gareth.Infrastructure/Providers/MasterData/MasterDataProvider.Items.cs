using System.Text.Json;
using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed partial class MasterDataProvider
{
    private readonly Dictionary<long, int> itemPrices = ItemTables
        .SelectMany(table => Load($"{table}.json", stream => ReadItemPrices(stream, $"{table}Id"), options.Directory))
        .ToDictionary();
    private readonly Dictionary<long, ExchangeItemMasterInfo> exchangeItems = Load("MasterExchangeItem.json", ReadExchangeItems, options.Directory);

    public int ItemPriceOf(long masterItemId) => itemPrices.GetValueOrDefault(masterItemId);

    public ExchangeItemMasterInfo? FindExchangeItem(long masterExchangeItemId) => exchangeItems.GetValueOrDefault(masterExchangeItemId);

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

    private static Dictionary<long, int> ReadItemPrices(Stream stream, string idColumn) => ReadItemColumn(stream, idColumn, "Price");

    private sealed record ExchangeItemRow
    {
        public long MasterExchangeItemId { get; init; }

        public int ExchangeConsumeType { get; init; }

        public long ExchangeComsumeItemId { get; init; }

        public int ExchangeAmount { get; init; }

        public long MasterRewardGroupId { get; init; }

        public int ExchangeLimitCount { get; init; }

        public int ExchangeResetType { get; init; }

        public long UnlockTargetMasterExchangeItemId { get; init; }
    }
}
