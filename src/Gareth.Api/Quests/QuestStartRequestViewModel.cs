using System.Text.Json;

namespace Gareth.Api.Quests;

public sealed record QuestStartRequestViewModel(
    long MasterQuestChapterId,
    IReadOnlyList<JsonElement>? Enemies,
    IReadOnlyList<JsonElement>? FriendSupporters,
    bool? IsRetry);
