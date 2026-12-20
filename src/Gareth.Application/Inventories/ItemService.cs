using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Inventories;

internal class ItemService(
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider) : IItemService
{
    public Task<ItemSale> SellAsync(string? userId, Balance sold) =>
        playerChanges.ApplyAsync(userId, player => player.SellItem(sold, masterDataProvider.ItemPriceOf(sold.MasterId)));
}
