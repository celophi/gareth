using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Lotteries;

namespace Gareth.Api.Lotteries;

public static class LotteryEndpoints
{
    public static IEndpointRouteBuilder MapLotteryEndpoints(this IEndpointRouteBuilder app)
    {
        var lottery = app.MapGameGroup("/lottery").WithTags("Lottery");

        lottery.MapPost("/gets", GetLotteriesAsync).WithName("LotteryGets");
        lottery.MapPost("/draw", DrawAsync).WithName("LotteryDraw");
        lottery.MapPost("/point/close", ClosePointsAsync).WithName("LotteryPointClose");

        return lottery;
    }

    private static async Task<GameResult> GetLotteriesAsync(
        HttpRequest httpRequest,
        ILotteryService lotteryService)
    {
        var overview = await lotteryService.ListAsync(httpRequest.PlayerId());

        return new GameResult(new LotteryGetsResponseViewModel(
            0,
            [.. overview.Lotteries.Select(lottery => LotteryStructViewModel.From(lottery, overview.ListedAt, overview.Region))],
            []));
    }

    private static async Task<GameResult> ClosePointsAsync(
        HttpRequest httpRequest,
        ILotteryService lotteryService)
    {
        var closed = await lotteryService.ClosePointsAsync(httpRequest.PlayerId());

        return new GameResult(new LotteryPointCloseResponseViewModel(0, RewardStructViewModel.Empty.WithRewards(closed)));
    }

    private static async Task<GameResult> DrawAsync(
        GameRequest<LotteryDrawRequestViewModel> request,
        HttpRequest httpRequest,
        ILotteryService lotteryService)
    {
        var userId = httpRequest.PlayerId();
        var outcome = await lotteryService.DrawAsync(userId, request.Payload.MasterLotteryId);

        var reward = RewardStructViewModel.Empty.WithGranted(outcome.GrantedCharacters, outcome.OwnedWeapons) with
        {
            Gifts = [.. outcome.Gifts.Select(GiftStructViewModel.From)],
            MemoryGems = [.. outcome.MemoryGems.Select(MemoryGemStructViewModel.From)],
        };

        return new GameResult(new LotteryDrawResponseViewModel
        {
            Code = 0,
            Lottery = LotteryStructViewModel.From(outcome.Lottery, outcome.DrawnAt, outcome.Region),
            LotteryResults = [.. outcome.Results.Select(result => new LotteryResultStructViewModel(
                result.LotteryRewardId, result.LotteryRewardType, result.IsNewGained))],
            Reward = reward,
            Items = [.. outcome.Items.Select(ItemStructViewModel.From)],
            Gems = GemStructViewModel.BalanceOf(outcome.Gems),
            Missions = [.. outcome.Missions.Select(MissionStructViewModel.From)],
        });
    }
}
