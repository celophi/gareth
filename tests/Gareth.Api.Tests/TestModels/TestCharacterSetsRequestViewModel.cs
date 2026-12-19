using System.Text.Json.Nodes;

namespace Gareth.Api.Tests.TestModels;

public sealed record TestCharacterSetsRequestViewModel
{
    public List<JsonNode?>? Characters { get; set; }

    public string? Hdr { get; set; }
}
