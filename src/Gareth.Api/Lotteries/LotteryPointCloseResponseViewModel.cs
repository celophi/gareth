using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Lotteries;

public sealed record LotteryPointCloseResponseViewModel(int Code, RewardStructViewModel Reward);
