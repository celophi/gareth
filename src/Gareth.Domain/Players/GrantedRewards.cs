using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;
using Gareth.Domain.Providers;

namespace Gareth.Domain.Players;

public sealed record GrantedRewards(
    IReadOnlyList<QuestRewardMasterInfo> Rewards,
    IReadOnlyList<LotteryEquipmentRoll> LotteryEquipmentRolls,
    IReadOnlyList<Balance> Items,
    IReadOnlyList<Balance> Points,
    int? Gems)
{
    public IReadOnlyList<PlayerWeapon> Weapons { get; init; } = [];

    public IReadOnlyList<MemoryGemRecord> MemoryGems { get; init; } = [];

    public IReadOnlyList<CharacterRecord> Characters { get; init; } = [];

    public IReadOnlyList<GiftRecord> Gifts { get; init; } = [];

    public IReadOnlyList<long> TitleIds { get; init; } = [];

    public IReadOnlyList<EquipmentRecord> Equipments { get; init; } = [];
}
