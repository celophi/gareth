namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record EquipmentDataModel
{
    public string EquipmentId { get; init; } = string.Empty;

    public long MasterEquipmentId { get; init; }

    public int Rarity { get; init; }

    public int Level { get; init; } = 1;

    public int Exp { get; init; }

    public long MasterEquipmentMainOptionId { get; init; }

    public List<EquipmentSubOptionDataModel> SubOptions { get; init; } = [];

    public string CharacterId { get; init; } = string.Empty;

    public bool IsLocked { get; init; }

    public long RegisteredAt { get; init; }
}
