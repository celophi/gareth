using Gareth.Domain.Inventories;

namespace Gareth.Domain.Players;

public sealed record CharacterProgress(string CharacterId, int Level, int Exp, IReadOnlyList<Balance> StatusItems)
{
    public long MasterWeaponId { get; init; }

    public IReadOnlyList<long> StrategyIds { get; init; } = [];

    public bool IsLocked { get; init; }
}
