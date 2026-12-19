using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;

namespace Gareth.Application.Lotteries;

public interface ILotteryService
{
    Task<LotteryDrawOutcome> DrawAsync(string? userId, long masterLotteryId);

    Task<GrantedRewards> ClosePointsAsync(string? userId);
}
