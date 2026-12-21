namespace Gareth.Domain.Characters;

public sealed record CharacterView(CharacterRecord Record, IReadOnlyList<string> EquipmentIds, string MemoryGemId);
