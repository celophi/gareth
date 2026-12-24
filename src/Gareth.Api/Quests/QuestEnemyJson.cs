using System.Text.Json;
using System.Text.Json.Nodes;
using Gareth.Domain.Quests;

namespace Gareth.Api.Quests;

public static class QuestEnemyJson
{
    public static QuestEnemy EnemyOf(JsonElement enemy) => new(
        NumberOf(enemy, "enemyId"),
        NumberOf(enemy, "masterQuestDropGroupId"),
        NumberOf(enemy, "masterEnemyId"),
        enemy.ValueKind == JsonValueKind.Object && enemy.TryGetProperty("isRandom", out var isRandom) && isRandom.ValueKind == JsonValueKind.True,
        (int)NumberOf(enemy, "appearCount"));

    public static long NumberOf(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt64(out var number)
            ? number
            : 0;

    public static JsonNode WithDrops(JsonElement enemy, QuestBattle battle)
    {
        var node = JsonNode.Parse(enemy.GetRawText())?.AsObject() ?? new JsonObject();
        node["masterQuestDropIds"] = new JsonArray([.. battle.DropsOf(NumberOf(enemy, "enemyId")).Select(id => JsonValue.Create(id))]);

        return node;
    }
}
