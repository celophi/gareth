using Gareth.Domain.Characters;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentChange(
    IReadOnlyList<CharacterView> Characters,
    IReadOnlyList<EquipmentRecord> Equipments);
