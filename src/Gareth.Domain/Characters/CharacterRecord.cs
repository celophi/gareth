using Gareth.Domain.Inventories;

namespace Gareth.Domain.Characters;

public sealed record CharacterRecord(
    string CharacterId,
    long MasterCharacterId,
    int Rarity,
    int Level,
    int Exp,
    long MasterWeaponId,
    DateTimeOffset RegisteredAt)
{
    public IReadOnlyList<long> ManaBoardPanelIds { get; init; } = [];

    public IReadOnlyList<Balance> StatusItems { get; init; } = [];

    public IReadOnlyList<long> StrategyIds { get; init; } = [];

    public bool IsLocked { get; init; }

    public int LimitBreakCount { get; init; }

    public bool HasMasterCharacter(long masterCharacterId) => MasterCharacterId == masterCharacterId;
}
