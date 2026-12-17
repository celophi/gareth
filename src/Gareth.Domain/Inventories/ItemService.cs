using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Inventories;

internal class ItemService(
    IPlayerService playerService,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider) : IItemService
{
    public async Task<ItemSale> SellAsync(string? userId, Balance sold)
    {
        var player = await playerService.GetAsync(userId);
        var price = masterDataProvider.ItemPriceOf(sold.MasterId);

        if (price <= 0 || sold.Quantity <= 0)
        {
            throw new GameException(GameErrorType.ItemNotSellable);
        }

        if (!player.Items.TrySpend([sold]))
        {
            throw new GameException(GameErrorType.ItemsInsufficient);
        }

        player.Points.Receive([new Balance(Balances.LucrePointId, price * sold.Quantity)]);
        await playerRepository.UpdateAsync(player);

        return new ItemSale(player.Items.Of(sold.MasterId), player.Points.Of(Balances.LucrePointId));
    }
}
