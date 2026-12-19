using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Lotteries;

internal class LotteryService(
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : ILotteryService
{
    public async Task<LotteryDrawOutcome> DrawAsync(string? userId, long masterLotteryId)
    {
        var player = await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

        var lottery = masterDataProvider.FindLottery(masterLotteryId)
            ?? throw new GameException(GameErrorType.LotteryNotFound, $"No MasterLottery row has id {masterLotteryId}.");

        var outcome = player.DrawLottery(lottery, masterDataProvider, randomProvider, timeProvider.GetUtcNow());

        if (outcome.IsRecorded)
        {
            await playerRepository.UpdateAsync(player);
        }

        return outcome;
    }

    public async Task<GrantedRewards> ClosePointsAsync(string? userId)
    {
        var player = await playerRepository.GetByNumberAsync(UserId.Parse(userId).AccountNumber)
            ?? throw new GameException(GameErrorType.PlayerNotFound);

        var closed = player.CloseLotteryPoints(masterDataProvider, timeProvider.GetUtcNow());

        if (closed.Items.Count > 0)
        {
            await playerRepository.UpdateAsync(player);
        }

        return closed;
    }
}
