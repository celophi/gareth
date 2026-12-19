namespace Gareth.Domain.Providers;

public sealed record QuestRewardMasterInfo(
    long MasterRewardId,
    long MasterRewardGroupId,
    int RewardType,
    long RewardItemId,
    int Quantity)
{
    public const int GemRewardType = 1;

    public const int ItemRewardType = 2;

    public const int CharacterRewardType = 3;

    public const int MemoryGemRewardType = 4;

    public const int LotteryEquipmentRewardType = 6;

    public const int WeaponRewardType = 7;

    public const int PointRewardType = 9;

    public const int TitleRewardType = 11;

    public const int FixedEquipmentRewardType = 15;

    public bool IsLotteryEquipment => RewardType == LotteryEquipmentRewardType;

    public bool IsKept => RewardType is GemRewardType or ItemRewardType or MemoryGemRewardType or LotteryEquipmentRewardType
        or WeaponRewardType or PointRewardType;
}
