using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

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
}
