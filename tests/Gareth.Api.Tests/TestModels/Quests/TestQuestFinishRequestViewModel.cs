using System.Text.Json.Nodes;

namespace Gareth.Api.Tests.TestModels.Quests;

public sealed record TestQuestFinishRequestViewModel
{
    public long MasterQuestChapterId { get; set; }

    public bool? IsCleared { get; set; }

    public int? ClearTime { get; set; }

    public List<TestQuestUsedItemViewModel>? ConsumeBattleItems { get; set; }

    public List<long>? MasterTreasureChestIds { get; set; }

    public List<JsonNode?>? Enemies { get; set; }

    public bool? IsIgnoreExp { get; set; }

    public List<JsonNode?>? Characters { get; set; }

    public int? ComboMaxCount { get; set; }

    public int? QuestStage { get; set; }

    public List<JsonNode?>? Skills { get; set; }

    public List<JsonNode?>? SpecialAttacks { get; set; }

    public List<JsonNode?>? ElementAttacks { get; set; }

    public JsonNode? RankingScoreDetail { get; set; }

    public string? Hdr { get; set; }
}
