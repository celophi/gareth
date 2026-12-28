namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterEquipRequestViewModel
{
    public string? CharacterId { get; set; }

    public List<string>? EquipmentIds { get; set; }

    public string? Hdr { get; set; }
}
