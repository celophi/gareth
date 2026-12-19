using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Gifts;
using Gareth.Application.Players;

namespace Gareth.Api.Gifts;

public static class GiftEndpoints
{
    public static IEndpointRouteBuilder MapGiftEndpoints(this IEndpointRouteBuilder app)
    {
        var gift = app.MapGroup("/api/gift").WithTags("Gift");

        gift.MapPost("/gets", GetGiftsAsync).WithName("GiftGets");
        gift.MapPost("/receive", ReceiveAsync).WithName("GiftReceive");

        return gift;
    }

    private static async Task<GameResult> GetGiftsAsync(
        GameRequest<GiftGetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new GiftGetsResponseViewModel(0, [.. player.UnreceivedGifts.Select(GiftStructViewModel.From)]));
    }

    private static async Task<GameResult> ReceiveAsync(
        GameRequest<GiftReceiveRequestViewModel> request,
        HttpRequest httpRequest,
        IGiftService giftService,
        IPlayerService playerService)
    {
        var userId = httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault();
        var receipt = await giftService.ReceiveAsync(userId, request.Payload.GiftIds ?? []);

        var reward = RewardStructViewModel.Empty.WithRewards(receipt.Rewards);
        if (receipt.GrantedCharacters.Count > 0)
        {
            var player = await playerService.GetAsync(userId);
            reward = reward.WithGranted(
                [.. receipt.GrantedCharacters.Select(CharacterStructViewModel.From)],
                [.. playerService.WeaponsOf(player).Select(weapon => new WeaponStructViewModel(
                    weapon.MasterWeaponId, weapon.RegisteredAt.ToUnixTimeSeconds()))],
                [.. playerService.WeaponLevelsOf(player).Select(level => new WeaponLevelStructViewModel(
                    level.WeaponType, level.Exp, level.Level))]);
        }

        return new GameResult(new GiftReceiveResponseViewModel(0, [.. receipt.ReceivedGifts.Select(GiftStructViewModel.From)], reward));
    }
}
