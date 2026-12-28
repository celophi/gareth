using Gareth.Application.Players;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Lotteries;

internal class LotteryService(
    IPlayerChanges playerChanges,
    IPlayerRepository playerRepository,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    TimeProvider timeProvider) : ILotteryService
{
    public async Task<LotteryOverview> ListAsync(UserId userId)
    {
        var player = await playerRepository.GetByNumberAsync(userId.AccountNumber) ?? throw new GameException(GameErrorType.PlayerNotFound);

        return new LotteryOverview([.. player.Lotteries], player.Region, timeProvider.GetUtcNow());
    }

    public Task<LotteryDrawOutcome> DrawAsync(UserId userId, long masterLotteryId) =>
        playerChanges.ApplyAsync(
            userId,
            player =>
            {
                var lottery = masterDataProvider.FindLottery(masterLotteryId)
                    ?? throw new GameException(GameErrorType.LotteryNotFound, $"No MasterLottery row has id {masterLotteryId}.");

                return player.DrawLottery(lottery, masterDataProvider, randomProvider, timeProvider.GetUtcNow());
            },
            outcome => outcome.IsRecorded);

    public Task<GrantedRewards> ClosePointsAsync(UserId userId) =>
        playerChanges.ApplyAsync(
            userId, player => player.CloseLotteryPoints(masterDataProvider, timeProvider.GetUtcNow()), closed => closed.Items.Count > 0);
}
