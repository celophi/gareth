using Gareth.Domain.Providers;

namespace Gareth.Domain.Equipments;

public interface IEquipmentSubOptionService
{
    IReadOnlyList<EquipmentSubOption> RollInitial(int rarity, EquipmentMainOptionMasterInfo mainOption);

    EquipmentSubOption? Improve(EquipmentRecord equipment);

    IReadOnlyList<EquipmentSubOption> Reset(EquipmentRecord equipment);
}
