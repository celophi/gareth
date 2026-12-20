namespace Gareth.Api.Characters;

public sealed record CharacterGrowthRequestViewModel(string? CharacterId, IReadOnlyList<string>? CharacterIds);
