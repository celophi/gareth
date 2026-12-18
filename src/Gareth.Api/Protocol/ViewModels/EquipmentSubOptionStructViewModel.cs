using Gareth.Domain.Equipments;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record EquipmentSubOptionStructViewModel(
    long MasterEquipmentSubOptionId,
    int Value,
    int ValueUpCount,
    bool IsDefault,
    bool IsHighStatus)
{
    public static EquipmentSubOptionStructViewModel From(EquipmentSubOption subOption) => new(
        subOption.MasterEquipmentSubOptionId,
        subOption.Value,
        subOption.ValueUpCount,
        subOption.IsDefault,
        subOption.IsHighStatus);
}
