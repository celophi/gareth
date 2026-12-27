using Gareth.Domain.Lotteries;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Lotteries;

public sealed record LotteryOverview(IReadOnlyList<LotteryRecord> Lotteries, GameRegion Region, DateTimeOffset ListedAt);
