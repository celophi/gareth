namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestCharacterViewModel
{
    public required string CharacterId { get; init; }

    public required long MasterCharacterId { get; init; }

    public required int Rarity { get; init; }

    public required int Exp { get; init; }

    public required int Level { get; init; }

    public required int LimitBreakCount { get; init; }

    public required long MasterWeaponId { get; init; }

    public required long MasterCostumeId { get; init; }

    public required IReadOnlyList<long> MasterManaBoardPanelIds { get; init; }

    public required IReadOnlyList<long> MasterCharacterStrategyIds { get; init; }

    public required string MemoryGemId { get; init; }

    public required IReadOnlyList<string> EquipmentIds { get; init; }

    public required IReadOnlyList<TestItemViewModel> StatusItems { get; init; }

    public required bool IsLocked { get; init; }

    public required long RegisteredAt { get; init; }
}
