using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record LotteryResultStructViewModel(long LotteryRewardId, int LotteryRewardType, bool IsNewGained);
