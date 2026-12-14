using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;

namespace Gareth.Api.Lotteries;

public record LotteryDrawRequestViewModel(long MasterLotteryId, string? Hdr);
