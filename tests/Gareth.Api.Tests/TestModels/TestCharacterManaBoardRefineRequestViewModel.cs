namespace Gareth.Api.Tests.TestModels;

public sealed record TestCharacterManaBoardRefineRequestViewModel
{
    public string? CharacterId { get; set; }

    public List<long>? MasterManaBoardPanelIds { get; set; }

    public bool? UseGem { get; set; }

    public string? Hdr { get; set; }
}
