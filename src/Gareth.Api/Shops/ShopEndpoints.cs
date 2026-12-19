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
        var userId = httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault();
        var outcome = await exchangeService.ExchangeAsync(userId, request.Payload.MasterExchangeItemId, request.Payload.Count);

        var reward = RewardStructViewModel.Empty.WithBalances(outcome.Items, outcome.Points) with
        {
            Gems = GemStructViewModel.BalanceOf(outcome.Gems),
            Gifts = [.. outcome.Gifts.Select(GiftStructViewModel.From)],
            Weapons = [.. outcome.Weapons.Select(weapon => new WeaponStructViewModel(weapon.MasterWeaponId, weapon.RegisteredAt.ToUnixTimeSeconds()))],
            MemoryGems = [.. outcome.MemoryGems.Select(MemoryGemStructViewModel.From)],
        };

        if (outcome.GrantedCharacters.Count > 0)
        {
            var player = await playerService.GetAsync(userId);
            reward = reward.WithGranted(
                [.. outcome.GrantedCharacters.Select(CharacterStructViewModel.From)],
                [.. playerService.WeaponsOf(player).Select(weapon => new WeaponStructViewModel(
                    weapon.MasterWeaponId, weapon.RegisteredAt.ToUnixTimeSeconds()))],
                [.. playerService.WeaponLevelsOf(player).Select(level => new WeaponLevelStructViewModel(
                    level.WeaponType, level.Exp, level.Level))]);
        }

        return new GameResult(new ShopExchangeResponseViewModel(0, reward, ExchangeStructViewModel.From(outcome.Exchange)));
    }
}
