namespace Gareth.Api.Characters;

public sealed record CharacterEquipRequestViewModel(string? CharacterId, IReadOnlyList<string>? EquipmentIds);
