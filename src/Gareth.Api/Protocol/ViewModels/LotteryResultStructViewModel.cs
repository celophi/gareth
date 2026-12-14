using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public record LotteryResultStructViewModel(long LotteryRewardId, int LotteryRewardType, bool IsNewGained);
