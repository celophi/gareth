using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Lotteries;

public sealed record LotteryGetsResponseViewModel(
    int Code,
    IReadOnlyList<LotteryStructViewModel> Lotteries,
    IReadOnlyList<object> TrialParties);
