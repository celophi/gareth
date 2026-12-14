namespace Gareth.Domain.Providers;

public sealed record LotteryEquipmentMasterInfo(
    long MasterLotteryEquipmentId,
    int Group,
    int LotteryEquipmentType,
    long MasterRewardId,
    int Rate)
{
    public const int FixedRewardType = 1;

    public bool IsFixedReward => LotteryEquipmentType == FixedRewardType;
}
