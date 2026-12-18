using Gareth.Domain.Lotteries;

namespace Gareth.Application.Lotteries;

public interface ILotteryService
{
    Task<LotteryDrawOutcome> DrawAsync(string? userId, long masterLotteryId);
}
