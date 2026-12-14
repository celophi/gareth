using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Api.Protocol.ViewModels;

public record RewardStructViewModel(
    IReadOnlyList<object> Items,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<object> LinkLevels,
    IReadOnlyList<object> MemoryGems,
    IReadOnlyList<object> Equipments,
    IReadOnlyList<WeaponStructViewModel> Weapons,
    IReadOnlyList<WeaponLevelStructViewModel> WeaponLevels,
    IReadOnlyList<object> Costumes,
    IReadOnlyList<object> Points,
    IReadOnlyList<object> Stamps,
    IReadOnlyList<object> Titles,
    IReadOnlyList<object> Gifts,
    IReadOnlyList<object> LotteryEquipmentRewards,
    IReadOnlyList<object> Gems,
    IReadOnlyList<MissionStructViewModel> Missions,
    IReadOnlyList<object> UserStatuses)
{
    public static RewardStructViewModel Empty => new([], [], [], [], [], [], [], [], [], [], [], [], [], [], [], []);

    public RewardStructViewModel WithGranted(
        IReadOnlyList<CharacterStructViewModel> characters,
        IReadOnlyList<WeaponStructViewModel> weapons,
        IReadOnlyList<WeaponLevelStructViewModel> weaponLevels) =>
        this with { Characters = characters, Weapons = weapons, WeaponLevels = weaponLevels };

    public RewardStructViewModel WithQuestRewards(
        IReadOnlyList<QuestRewardMasterInfo> rewards,
        IReadOnlyList<LotteryEquipmentRoll> lotteryEquipmentRolls)
    {
        var granted = rewards.Concat(lotteryEquipmentRolls.SelectMany(roll => roll.RolledRewards)).ToList();

        return this with
        {
            Gems = granted.Where(reward => reward.RewardType == GemRewardType)
                .Select(reward => (object)new { chargeAmount = 0, freeAmount = reward.Quantity })
                .ToList(),
            Items = [.. granted.Where(reward => reward.RewardType == ItemRewardType)
                .Select(reward => (object)new { masterItemId = reward.RewardItemId, quantity = reward.Quantity })],
            LotteryEquipmentRewards = [.. lotteryEquipmentRolls
                .Select(roll => (object)new
                {
                    masterRewardId = roll.LotteryReward.MasterRewardId,
                    masterRewardIds = roll.RolledRewards.Select(reward => reward.MasterRewardId).ToArray(),
                    userEquipmentIds = Array.Empty<string>(),
                })],
        };
    }

    private const int GemRewardType = 1;

    private const int ItemRewardType = 2;

}
