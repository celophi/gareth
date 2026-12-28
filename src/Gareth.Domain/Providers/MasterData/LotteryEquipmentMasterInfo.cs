namespace Gareth.Domain.Providers.MasterData;

public sealed record LotteryEquipmentMasterInfo(
    long MasterLotteryEquipmentId,
    int Group,
    int LotteryEquipmentType,
    long MasterLotteryEquipmentSeriesGroupId,
    int Rarity,
    EquipmentTypes AllowedTypes,
    long MasterRewardId,
    int Rate)
{
    public const int FixedRewardType = 1;
    public const int RolledEquipmentType = 2;

    public bool IsFixedReward => LotteryEquipmentType == FixedRewardType;

    public bool Allows(EquipmentMasterInfo equipment) => AllowedTypes.HasFlag((EquipmentTypes)(1 << (equipment.EquipmentType - 1)));
}
