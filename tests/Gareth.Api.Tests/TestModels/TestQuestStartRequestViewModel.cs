using System.Text.Json.Nodes;

namespace Gareth.Api.Tests.TestModels;

public record TestQuestStartRequestViewModel
{
    public long MasterQuestChapterId { get; set; }

    public List<JsonNode?>? Enemies { get; set; }

    public bool? IsRetry { get; set; }

    public string? Hdr { get; set; }
}
