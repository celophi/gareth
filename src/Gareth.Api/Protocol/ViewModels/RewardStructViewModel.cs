using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RewardStructViewModel(
    IReadOnlyList<ItemStructViewModel> Items,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<object> LinkLevels,
    IReadOnlyList<object> MemoryGems,
    IReadOnlyList<EquipmentStructViewModel> Equipments,
    IReadOnlyList<WeaponStructViewModel> Weapons,
    IReadOnlyList<WeaponLevelStructViewModel> WeaponLevels,
    IReadOnlyList<object> Costumes,
    IReadOnlyList<PointStructViewModel> Points,
    IReadOnlyList<object> Stamps,
    IReadOnlyList<object> Titles,
    IReadOnlyList<GiftStructViewModel> Gifts,
    IReadOnlyList<object> LotteryEquipmentRewards,
    IReadOnlyList<GemStructViewModel> Gems,
    IReadOnlyList<MissionStructViewModel> Missions,
    IReadOnlyList<object> UserStatuses)
{
    public static RewardStructViewModel Empty => new([], [], [], [], [], [], [], [], [], [], [], [], [], [], [], []);

    public RewardStructViewModel WithGranted(
        IReadOnlyList<CharacterStructViewModel> characters,
        IReadOnlyList<WeaponStructViewModel> weapons,
        IReadOnlyList<WeaponLevelStructViewModel> weaponLevels) =>
        this with { Characters = characters, Weapons = weapons, WeaponLevels = weaponLevels };

    public RewardStructViewModel WithBalances(IReadOnlyList<Balance> items, IReadOnlyList<Balance> points) =>
        this with
        {
            Items = [.. items.Select(ItemStructViewModel.From)],
            Points = [.. points.Select(PointStructViewModel.From)],
        };

    public RewardStructViewModel WithRewards(GrantedRewards granted) =>
        WithBalances(granted.Items, granted.Points) with
        {
            Gems = GemStructViewModel.BalanceOf(granted.Gems),
            Equipments = [.. granted.LotteryEquipmentRolls.SelectMany(roll => roll.RolledEquipments).Select(EquipmentStructViewModel.From)],
            Weapons = [.. granted.Weapons.Select(weapon => new WeaponStructViewModel(weapon.MasterWeaponId, weapon.RegisteredAt.ToUnixTimeSeconds()))],
            LotteryEquipmentRewards = [.. granted.LotteryEquipmentRolls
                .Select(roll => (object)new
                {
                    masterRewardId = roll.LotteryReward.MasterRewardId,
                    masterRewardIds = roll.RolledRewards.Select(reward => reward.MasterRewardId).ToArray(),
                    userEquipmentIds = roll.RolledEquipments.Select(equipment => equipment.EquipmentId).ToArray(),
                })],
        };
}
