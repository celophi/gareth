namespace Gareth.Api.Characters;

public record CharacterEquipRequestViewModel(string? CharacterId, IReadOnlyList<string>? EquipmentIds);
