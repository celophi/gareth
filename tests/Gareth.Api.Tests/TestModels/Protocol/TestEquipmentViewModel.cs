namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestEquipmentViewModel
{
    public required string EquipmentId { get; init; }

    public required long MasterEquipmentId { get; init; }

    public required int Rarity { get; init; }

    public required int Exp { get; init; }

    public required int Level { get; init; }

    public required long MasterEquipmentMainOptionId { get; init; }

    public required IReadOnlyList<TestEquipmentSubOptionViewModel> SubOptions { get; init; }

    public required string CharacterId { get; init; }

    public required bool IsLocked { get; init; }

    public required long RegisteredAt { get; init; }

    public required long MasterFixedEquipmentId { get; init; }
}
