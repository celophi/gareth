namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal record EquipmentSubOptionDataModel
{
    public long MasterEquipmentSubOptionId { get; init; }

    public int Value { get; init; }

    public int ValueUpCount { get; init; }

    public bool IsDefault { get; init; }

    public bool IsHighStatus { get; init; }
}
