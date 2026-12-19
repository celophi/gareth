using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Equipments;

namespace Gareth.Api.Equipments;

public sealed record EquipmentResetResponseViewModel(
    int Code,
    EquipmentStructViewModel Equipment,
    ItemStructViewModel Item,
    PointStructViewModel Point,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    public static EquipmentResetResponseViewModel From(EquipmentReset reset) => new(
        0,
        EquipmentStructViewModel.From(reset.Equipment),
        ItemStructViewModel.From(reset.Hammers),
        PointStructViewModel.From(reset.Lucre),
        []);
}
