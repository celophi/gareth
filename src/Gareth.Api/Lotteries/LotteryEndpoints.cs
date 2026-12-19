using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Lotteries;
using Gareth.Application.Players;

namespace Gareth.Api.Lotteries;

public static class LotteryEndpoints
{
    public static IEndpointRouteBuilder MapLotteryEndpoints(this IEndpointRouteBuilder app)
    {
        var lottery = app.MapGroup("/api/lottery").WithTags("Lottery");

        lottery.MapPost("/gets", GetLotteriesAsync).WithName("LotteryGets");
        lottery.MapPost("/draw", DrawAsync).WithName("LotteryDraw");
        lottery.MapPost("/point/close", ClosePointsAsync).WithName("LotteryPointClose");

        return lottery;
    }

    private static async Task<GameResult> GetLotteriesAsync(
        HttpRequest httpRequest,
        IPlayerService playerService,
        TimeProvider timeProvider)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());
        var now = timeProvider.GetUtcNow();

        return new GameResult(new LotteryGetsResponseViewModel(
            0,
            [.. player.Lotteries.Select(lottery => LotteryStructViewModel.From(lottery, now, player.Region))],
            []));
    }

    private static async Task<GameResult> ClosePointsAsync(
        GameRequest<LotteryPointCloseRequestViewModel> request,
        HttpRequest httpRequest,
        ILotteryService lotteryService)
    {
        var closed = await lotteryService.ClosePointsAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new LotteryPointCloseResponseViewModel(0, RewardStructViewModel.Empty.WithRewards(closed)));
    }

    private static async Task<GameResult> DrawAsync(
        GameRequest<LotteryDrawRequestViewModel> request,
        HttpRequest httpRequest,
        ILotteryService lotteryService,
        IPlayerService playerService,
        TimeProvider timeProvider)
    {
        var userId = httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault();
        var outcome = await lotteryService.DrawAsync(userId, request.Payload.MasterLotteryId);
        var player = await playerService.GetAsync(userId);

        var reward = RewardStructViewModel.Empty.WithGranted(
            [.. outcome.GrantedCharacters.Select(CharacterStructViewModel.From)],
            [.. playerService.WeaponsOf(player).Select(weapon => new WeaponStructViewModel(
                weapon.MasterWeaponId, weapon.RegisteredAt.ToUnixTimeSeconds()))],
            [.. playerService.WeaponLevelsOf(player).Select(level => new WeaponLevelStructViewModel(
                level.WeaponType, level.Exp, level.Level))]) with
        {
            Gifts = [.. outcome.Gifts.Select(GiftStructViewModel.From)],
            MemoryGems = [.. outcome.MemoryGems.Select(MemoryGemStructViewModel.From)],
        };

        return new GameResult(new LotteryDrawResponseViewModel
        {
            Code = 0,
            Lottery = LotteryStructViewModel.From(outcome.Lottery, timeProvider.GetUtcNow(), player.Region),
            LotteryResults = [.. outcome.Results.Select(result => new LotteryResultStructViewModel(
                result.LotteryRewardId, result.LotteryRewardType, result.IsNewGained))],
            Reward = reward,
            Items = [.. outcome.Items.Select(ItemStructViewModel.From)],
            Gems = GemStructViewModel.BalanceOf(outcome.Gems),
            Missions = [.. outcome.Missions.Select(MissionStructViewModel.From)],
        });
    }
}
