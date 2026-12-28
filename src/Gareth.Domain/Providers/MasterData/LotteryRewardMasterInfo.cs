using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record LotteryRewardMasterInfo(long MasterLotteryRewardId, int LotteryRewardType, long LotteryRewardId)
{
    public bool IsCharacter => LotteryRewardType == (int)RewardType.Character;

    public bool IsMemoryGem => LotteryRewardType == (int)RewardType.MemoryGem;
}
