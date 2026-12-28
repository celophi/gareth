using System.Text.Json.Nodes;

namespace Gareth.Api.Tests.TestModels.Characters;

public sealed record TestCharacterSetsRequestViewModel
{
    public List<JsonNode?>? Characters { get; set; }

    public string? Hdr { get; set; }
}
