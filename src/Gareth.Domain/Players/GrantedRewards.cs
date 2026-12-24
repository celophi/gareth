using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;

namespace Gareth.Domain.Players;

public sealed record GrantedRewards(
    IReadOnlyList<Balance> Items,
    IReadOnlyList<Balance> Points,
    int? Gems)
{
    public IReadOnlyList<LotteryEquipmentRoll> LotteryEquipmentRolls { get; init; } = [];

    public IReadOnlyList<PlayerWeapon> Weapons { get; init; } = [];

    public OwnedWeapons OwnedWeapons { get; init; } = OwnedWeapons.None;

    public IReadOnlyList<MemoryGemRecord> MemoryGems { get; init; } = [];

    public IReadOnlyList<CharacterRecord> Characters { get; init; } = [];

    public IReadOnlyList<GiftRecord> Gifts { get; init; } = [];

    public IReadOnlyList<long> TitleIds { get; init; } = [];

    public IReadOnlyList<long> StampGroupIds { get; init; } = [];

    public IReadOnlyList<EquipmentRecord> Equipments { get; init; } = [];
}
