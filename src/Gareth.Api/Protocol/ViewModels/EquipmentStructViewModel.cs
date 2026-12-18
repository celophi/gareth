using Gareth.Domain.Equipments;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record EquipmentStructViewModel(
    string EquipmentId,
    long MasterEquipmentId,
    int Rarity,
    int Exp,
    int Level,
    long MasterEquipmentMainOptionId,
    IReadOnlyList<EquipmentSubOptionStructViewModel> SubOptions,
    string CharacterId,
    bool IsLocked,
    long RegisteredAt,
    long MasterFixedEquipmentId)
{
    public static EquipmentStructViewModel From(EquipmentRecord equipment) => new(
        equipment.EquipmentId,
        equipment.MasterEquipmentId,
        equipment.Rarity,
        equipment.Exp,
        equipment.Level,
        equipment.MasterEquipmentMainOptionId,
        [.. equipment.SubOptions.Select(EquipmentSubOptionStructViewModel.From)],
        equipment.CharacterId,
        equipment.IsLocked,
        equipment.RegisteredAt.ToUnixTimeSeconds(),
        0);
}
