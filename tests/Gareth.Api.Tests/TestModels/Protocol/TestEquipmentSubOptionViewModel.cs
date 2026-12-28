namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestEquipmentSubOptionViewModel
{
    public required long MasterEquipmentSubOptionId { get; init; }

    public required int Value { get; init; }

    public required int ValueUpCount { get; init; }

    public required bool IsDefault { get; init; }

    public required bool IsHighStatus { get; init; }
}
