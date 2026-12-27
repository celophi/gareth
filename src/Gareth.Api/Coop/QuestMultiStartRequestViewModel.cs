using System.Text.Json;
using Gareth.Api.Quests;
using Gareth.Domain.Quests;

namespace Gareth.Api.Coop;

public sealed record QuestMultiStartRequestViewModel(
    long MasterQuestChapterId,
    IReadOnlyList<long>? BoostItemIds,
    IReadOnlyList<JsonElement>? Enemies,
    string? QuestMultiRoomId,
    bool? IsRetry)
{
    public QuestStart ToQuestStart() =>
        new(MasterQuestChapterId, [.. (Enemies ?? []).Select(QuestEnemyJson.EnemyOf)], IsRetry ?? false)
        {
            BoostItemIds = BoostItemIds ?? [],
            CoopRoomId = QuestMultiRoomId ?? string.Empty,
        };
}
