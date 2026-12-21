using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Exchanges;
using Gareth.Application.Players;

namespace Gareth.Api.Shops;

public static class ShopEndpoints
{
    public static IEndpointRouteBuilder MapShopEndpoints(this IEndpointRouteBuilder app)
    {
        var shop = app.MapGroup("/api/shop").WithTags("Shop");

        shop.MapPost("/exchange", ExchangeAsync).WithName("ShopExchange");

        return shop;
    }

    private static async Task<GameResult> ExchangeAsync(
        GameRequest<ShopExchangeRequestViewModel> request,
        HttpRequest httpRequest,
        IExchangeService exchangeService,
        IPlayerService playerService)
    {
        var userId = httpRequest.PlayerId();
        var outcome = await exchangeService.ExchangeAsync(userId, request.Payload.MasterExchangeItemId, request.Payload.Count);

        var reward = RewardStructViewModel.Empty.WithBalances(outcome.Items, outcome.Points) with
        {
            Gems = GemStructViewModel.BalanceOf(outcome.Gems),
            Gifts = [.. outcome.Gifts.Select(GiftStructViewModel.From)],
            Weapons = [.. outcome.Weapons.Select(WeaponStructViewModel.From)],
            MemoryGems = [.. outcome.MemoryGems.Select(MemoryGemStructViewModel.From)],
        };

        if (outcome.GrantedCharacters.Count > 0)
        {
            var player = await playerService.GetAsync(userId);
            reward = reward.WithGrantedCharacters(outcome.GrantedCharacters, playerService.WeaponsOf(player), playerService.WeaponLevelsOf(player));
        }

        return new GameResult(new ShopExchangeResponseViewModel(0, reward, ExchangeStructViewModel.From(outcome.Exchange)));
    }
}
