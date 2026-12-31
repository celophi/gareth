namespace Gareth.Domain.Providers.MasterData;

public partial interface IMasterDataProvider
{
    int ItemPriceOf(long masterItemId);

    ExchangeItemMasterInfo? FindExchangeItem(long masterExchangeItemId);

    IReadOnlyList<EventPointMasterInfo> EventPoints { get; }

    IReadOnlyList<InventoryItemMasterInfo> InventoryItems { get; }

    BoostItemMasterInfo? FindBoostItem(long masterItemId);
}
