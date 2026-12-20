using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Equipments;

namespace Gareth.Api.Equipments;

public sealed record EquipmentRefineResponseViewModel(
    int Code,
    EquipmentStructViewModel Equipment,
    IReadOnlyList<EquipmentSubOptionStructViewModel> SubOptions,
    IReadOnlyList<ItemStructViewModel> Items,
    PointStructViewModel Point,
    int SuccessStatus,
    IReadOnlyList<MissionStructViewModel> Missions)
{
    private const int NormalSuccess = 0;

    public static EquipmentRefineResponseViewModel From(EquipmentUpgrade upgrade) => new(
        0,
        EquipmentStructViewModel.From(upgrade.Equipment),
        [.. upgrade.ImprovedSubOptions.Select(EquipmentSubOptionStructViewModel.From)],
        [.. upgrade.Items.Select(ItemStructViewModel.From)],
        PointStructViewModel.From(upgrade.Lucre),
        NormalSuccess,
        [.. upgrade.Missions.Select(MissionStructViewModel.From)]);
}
