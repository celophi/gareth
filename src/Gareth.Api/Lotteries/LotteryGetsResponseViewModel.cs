using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Lotteries;
using Gareth.Domain.Players;

namespace Gareth.Api.Lotteries;

public sealed record LotteryGetsResponseViewModel(
    int Code,
    IReadOnlyList<LotteryStructViewModel> Lotteries,
    IReadOnlyList<object> TrialParties);
