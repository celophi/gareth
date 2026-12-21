using Gareth.Domain.Characters;
using Gareth.Domain.Players;

namespace Gareth.Domain.Equipments;

public sealed record EquipmentChange(
    Player Player,
    IReadOnlyList<CharacterRecord> Characters,
    IReadOnlyList<EquipmentRecord> Equipments);
