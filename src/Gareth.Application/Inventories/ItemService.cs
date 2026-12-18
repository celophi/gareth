using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Application.Inventories;

internal class ItemService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider) : IItemService
{
    public async Task<ItemSale> SellAsync(string? userId, Balance sold)
    {
        var player = await playerService.GetAsync(userId);
        var sale = player.SellItem(sold, masterDataProvider.ItemPriceOf(sold.MasterId));
        await playerRepository.UpdateAsync(player);

        return sale;
    }
}
