namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterGrowthRequestViewModel
{
    public string? CharacterId { get; set; }

    public List<string>? CharacterIds { get; set; }

    public string? Hdr { get; set; }
}
