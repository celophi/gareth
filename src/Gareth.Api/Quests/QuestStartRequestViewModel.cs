using System.Text.Json;

namespace Gareth.Api.Quests;

public sealed record QuestStartRequestViewModel(
    long MasterQuestChapterId,
    IReadOnlyList<JsonElement>? Enemies,
    bool? IsRetry);
