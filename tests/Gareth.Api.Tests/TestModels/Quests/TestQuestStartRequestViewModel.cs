using System.Text.Json.Nodes;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestStartRequestViewModel
{
    public long MasterQuestChapterId { get; set; }

    public List<long>? BoostItemIds { get; set; }

    public List<JsonNode?>? Enemies { get; set; }

    public List<JsonNode?>? FriendSupporters { get; set; }

    public bool? IsRetry { get; set; }

    public string? Hdr { get; set; }
}
