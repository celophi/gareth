using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Providers.MasterData;

public sealed record QuestRewardMasterInfo(
    long MasterRewardId,
    long MasterRewardGroupId,
    RewardType RewardType,
    long RewardItemId,
    int Quantity,
    bool IsGift = false)
{
    public Reward Reward => new(RewardType, RewardItemId, Quantity);

    public bool IsLotteryEquipment => RewardType == RewardType.LotteryEquipment;

    public bool IsKept => RewardType is RewardType.Gem or RewardType.Item or RewardType.MemoryGem or RewardType.LotteryEquipment
        or RewardType.Weapon or RewardType.Point or RewardType.Character;
}
