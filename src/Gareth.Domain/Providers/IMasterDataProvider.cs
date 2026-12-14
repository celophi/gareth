namespace Gareth.Domain.Providers;

public interface IMasterDataProvider
{
    QuestChapterMasterInfo GetQuestChapter(long masterQuestChapterId);

    CharacterMasterInfo GetCharacter(long masterCharacterId);

    LotteryMasterInfo? FindLottery(long masterLotteryId);

    IReadOnlyList<LotteryRateGroup> RateGroupsOf(long masterLotteryRateGroupId);

    IReadOnlyList<LotteryRewardMasterInfo> RewardsOf(long masterLotteryRewardGroupId);

    IReadOnlyList<QuestRewardMasterInfo> QuestRewardsOf(long masterRewardGroupId);

    QuestRewardMasterInfo? FindReward(long masterRewardId);

    IReadOnlyList<LotteryEquipmentMasterInfo> LotteryEquipmentsOf(long masterLotteryEquipmentGroupId);

    int WeaponTypeOf(long masterWeaponId);
}
