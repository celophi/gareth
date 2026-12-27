using System.Text.Json;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;

namespace Gareth.Api.Quests;

public sealed record QuestStartRequestViewModel(
    long MasterQuestChapterId,
    IReadOnlyList<long>? BoostItemIds,
    IReadOnlyList<JsonElement>? Enemies,
    IReadOnlyList<JsonElement>? FriendSupporters,
    bool? IsRetry)
{
    public QuestStart ToQuestStart() =>
        new(MasterQuestChapterId, [.. (Enemies ?? []).Select(QuestEnemyJson.EnemyOf)], IsRetry ?? false)
        {
            BoostItemIds = BoostItemIds ?? [],
            Helpers =
            [
                .. (FriendSupporters ?? [])
                    .Select(supporter => (
                        UserId: UserId.From(QuestEnemyJson.NumberOf(supporter, "userId")),
                        Attribute: (int)QuestEnemyJson.NumberOf(supporter, "attribute")))
                    .Where(supporter => supporter.UserId is not null)
                    .Select(supporter => new QuestHelper(supporter.UserId!.AccountNumber, supporter.Attribute)),
            ],
        };
}
