using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;

namespace Gareth.Application.Lotteries;

public interface ILotteryService
{
    Task<LotteryOverview> ListAsync(UserId userId);

    Task<LotteryDrawOutcome> DrawAsync(UserId userId, long masterLotteryId);

    Task<GrantedRewards> ClosePointsAsync(UserId userId);
}
