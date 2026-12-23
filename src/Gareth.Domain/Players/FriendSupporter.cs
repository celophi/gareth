using Gareth.Domain.Characters;
using Gareth.Domain.Equipments;
using Gareth.Domain.MemoryGems;

namespace Gareth.Domain.Players;

public sealed record FriendSupporter(
    int Attribute, CharacterView Character, MemoryGemRecord? MemoryGem, IReadOnlyList<EquipmentRecord> Equipments, long Power);
