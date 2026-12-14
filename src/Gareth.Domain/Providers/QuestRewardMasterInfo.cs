namespace Gareth.Domain.Providers;

public sealed record QuestRewardMasterInfo(
    long MasterRewardId,
    long MasterRewardGroupId,
    int RewardType,
    long RewardItemId,
    int Quantity)
{
    public const int LotteryEquipmentRewardType = 6;

    public bool IsLotteryEquipment => RewardType == LotteryEquipmentRewardType;
}
