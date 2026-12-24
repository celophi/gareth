using Gareth.Domain.Characters;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record RewardStructViewModel(
    IReadOnlyList<ItemStructViewModel> Items,
    IReadOnlyList<CharacterStructViewModel> Characters,
    IReadOnlyList<LinkLevelStructViewModel> LinkLevels,
    IReadOnlyList<MemoryGemStructViewModel> MemoryGems,
    IReadOnlyList<EquipmentStructViewModel> Equipments,
    IReadOnlyList<WeaponStructViewModel> Weapons,
    IReadOnlyList<WeaponLevelStructViewModel> WeaponLevels,
    IReadOnlyList<object> Costumes,
    IReadOnlyList<PointStructViewModel> Points,
    IReadOnlyList<StampStructViewModel> Stamps,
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

    public RewardStructViewModel WithGrantedCharacters(IReadOnlyList<CharacterRecord> characters, OwnedWeapons owned) =>
        characters.Count == 0 ? this : WithGranted(characters, owned);

    public RewardStructViewModel WithGranted(IReadOnlyList<CharacterRecord> characters, OwnedWeapons owned) =>
        WithGranted(
            [.. characters.Select(CharacterStructViewModel.From)],
            [.. owned.Weapons.Select(WeaponStructViewModel.From)],
            [.. owned.Levels.Select(WeaponLevelStructViewModel.From)]);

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
            MemoryGems = [.. granted.MemoryGems.Select(MemoryGemStructViewModel.From)],
            Equipments =
            [
                .. granted.LotteryEquipmentRolls.SelectMany(roll => roll.RolledEquipments).Select(EquipmentStructViewModel.From),
                .. granted.Equipments.Select(EquipmentStructViewModel.From),
            ],
            Characters = [.. Characters, .. granted.Characters.Select(CharacterStructViewModel.From)],
            Gifts = [.. Gifts, .. granted.Gifts.Select(GiftStructViewModel.From)],
            Titles = [.. Titles, .. granted.TitleIds.Select(titleId => new TitleStructViewModel(titleId))],
            Stamps = [.. Stamps, .. granted.StampGroupIds.Select(stampGroupId => new StampStructViewModel(stampGroupId))],
            Weapons = [.. granted.Weapons.Select(WeaponStructViewModel.From)],
            LotteryEquipmentRewards = [.. granted.LotteryEquipmentRolls
                .Select(roll => (object)new
                {
                    masterRewardId = roll.LotteryReward.MasterRewardId,
                    masterRewardIds = roll.RolledRewards.Select(reward => reward.MasterRewardId).ToArray(),
                    userEquipmentIds = roll.RolledEquipments.Select(equipment => equipment.EquipmentId).ToArray(),
                })],
        };
}
