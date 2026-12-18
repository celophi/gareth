using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Inventories;
using Gareth.Domain.Inventories;

namespace Gareth.Api.Items;

public static class ItemEndpoints
{
    public static IEndpointRouteBuilder MapItemEndpoints(this IEndpointRouteBuilder app)
    {
        var item = app.MapGroup("/api/item").WithTags("Item");

        item.MapPost("/sell", SellAsync).WithName("ItemSell");

        return item;
    }

    private static async Task<GameResult> SellAsync(
        GameRequest<ItemSellRequestViewModel> request,
        HttpRequest httpRequest,
        IItemService itemService)
    {
        var sale = await itemService.SellAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            new Balance(request.Payload.Item?.MasterItemId ?? 0, request.Payload.Item?.Quantity ?? 0));

        return new GameResult(new ItemSellResponseViewModel(0, RewardStructViewModel.Empty.WithBalances([sale.Item], [sale.Lucre])));
    }
}
