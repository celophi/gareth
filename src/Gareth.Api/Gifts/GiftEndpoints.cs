using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Gifts;
using Gareth.Application.Players;

namespace Gareth.Api.Gifts;

public static class GiftEndpoints
{
    public static IEndpointRouteBuilder MapGiftEndpoints(this IEndpointRouteBuilder app)
    {
        var gift = app.MapGameGroup("/gift").WithTags("Gift");

        gift.MapPost("/gets", GetGiftsAsync).WithName("GiftGets");
        gift.MapPost("/receive", ReceiveAsync).WithName("GiftReceive");

        return gift;
    }

    private static async Task<GameResult> GetGiftsAsync(
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.PlayerId());

        return new GameResult(new GiftGetsResponseViewModel(0, [.. playerService.GiftsOf(player).Select(GiftStructViewModel.From)]));
    }

    private static async Task<GameResult> ReceiveAsync(
        GameRequest<GiftReceiveRequestViewModel> request,
        HttpRequest httpRequest,
        IGiftService giftService)
    {
        var userId = httpRequest.PlayerId();
        var receipt = await giftService.ReceiveAsync(userId, request.Payload.GiftIds ?? []);

        var reward = RewardStructViewModel.Empty.WithRewards(receipt.Rewards)
            .WithGrantedCharacters(receipt.Rewards.Characters, receipt.Rewards.OwnedWeapons);

        return new GameResult(new GiftReceiveResponseViewModel(0, [.. receipt.ReceivedGifts.Select(GiftStructViewModel.From)], reward));
    }
}
