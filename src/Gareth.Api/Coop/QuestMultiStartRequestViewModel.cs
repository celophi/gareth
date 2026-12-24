using System.Text.Json;

namespace Gareth.Api.Coop;

public sealed record QuestMultiStartRequestViewModel(
    long MasterQuestChapterId,
    IReadOnlyList<long>? BoostItemIds,
    IReadOnlyList<JsonElement>? Enemies,
    string? QuestMultiRoomId,
    bool? IsRetry);
