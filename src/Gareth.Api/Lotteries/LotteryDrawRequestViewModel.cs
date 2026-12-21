using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Lotteries;

public sealed record LotteryDrawRequestViewModel(long MasterLotteryId, string? Hdr);
