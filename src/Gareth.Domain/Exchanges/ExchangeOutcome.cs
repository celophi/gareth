using Gareth.Domain.Characters;
using Gareth.Domain.Gifts;
using Gareth.Domain.Inventories;
using Gareth.Domain.MemoryGems;

namespace Gareth.Domain.Exchanges;

public sealed record ExchangeOutcome(
    ExchangeRecord Exchange,
    IReadOnlyList<CharacterRecord> GrantedCharacters,
    IReadOnlyList<GiftRecord> Gifts,
    IReadOnlyList<Balance> Items,
    IReadOnlyList<Balance> Points,
    int? Gems)
{
    public IReadOnlyList<PlayerWeapon> Weapons { get; init; } = [];

    public OwnedWeapons OwnedWeapons { get; init; } = OwnedWeapons.None;

    public IReadOnlyList<MemoryGemRecord> MemoryGems { get; init; } = [];
}
