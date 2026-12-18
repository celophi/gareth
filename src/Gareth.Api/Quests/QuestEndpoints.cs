using System.Text.Json.Nodes;
using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Api.Users;
using Gareth.Application.Players;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;

namespace Gareth.Api.Quests;

public static class QuestEndpoints
{
    public static IEndpointRouteBuilder MapQuestEndpoints(this IEndpointRouteBuilder app)
    {
        var quest = app.MapGroup("/api/quest").WithTags("Quest");

        quest.MapPost("/start", StartAsync).WithName("QuestStart");
        quest.MapPost("/finish", FinishAsync).WithName("QuestFinish");
        quest.MapPost("/supporter/gets", GetSupportersAsync).WithName("QuestSupporterGets");

        return quest;
    }

    private static async Task<GameResult> StartAsync(
        GameRequest<QuestStartRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService,
        TimeProvider timeProvider)
    {
        var enemies = request.Payload.Enemies ?? [];
        var (player, chapter, battle) = await playerService.StartQuestAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MasterQuestChapterId,
            [.. enemies.Select(enemy => new QuestEnemy(NumberOf(enemy, "enemyId"), NumberOf(enemy, "masterQuestDropGroupId")))]);

        return new GameResult(new QuestStartResponseViewModel(
            0,
            QuestChapterStructViewModel.From(chapter),
            UserStatusViewModel.From(player.StatusAt(timeProvider.GetUtcNow())),
            [],
            [],
            [.. enemies.Select(enemy => WithDrops(enemy, battle.DropsOf(NumberOf(enemy, "enemyId"))))]));
    }

    private static async Task<GameResult> FinishAsync(
        GameRequest<QuestFinishRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService,
        TimeProvider timeProvider)
    {
        var outcome = await playerService.FinishQuestAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            new QuestPlay(
                request.Payload.MasterQuestChapterId,
                request.Payload.IsCleared ?? false,
                request.Payload.ClearTime ?? 0,
                request.Payload.MasterTreasureChestIds ?? [],
                [.. (request.Payload.ConsumeBattleItems ?? []).Select(item => new Balance(item.MasterItemId, item.Quantity))],
                [
                    .. (request.Payload.Enemies ?? [])
                        .OfType<QuestFinishEnemyViewModel>()
                        .Select(enemy => new QuestEnemyDefeat(enemy.EnemyId, enemy.DefeatCount ?? 0)),
                ]));

        return new GameResult(new QuestFinishResponseViewModel
        {
            Code = 0,
            IsFirstCleared = outcome.IsFirstCleared,
            UserExp = outcome.UserExp,
            CharacterExp = outcome.UnitExp,
            UnitExp = outcome.UnitExp,
            Lucre = outcome.Lucre,
            ClearRewardIds = [.. outcome.ClearRewards.Select(reward => reward.MasterRewardId)],
            PartyCharacters = [.. outcome.Player.PartyCharacters().Select(QuestPartyCharacterStructViewModel.From)],
            UserStatus = UserStatusViewModel.From(outcome.Player.StatusAt(timeProvider.GetUtcNow())),
            QuestChapter = QuestChapterStructViewModel.From(outcome.QuestChapter),
            Reward = RewardStructViewModel.Empty.WithRewards(outcome.Granted),
            DropRewardIds = outcome.DropRewardIds,
        });
    }

    private static Task<GameResult> GetSupportersAsync() =>
        Task.FromResult(new GameResult(new QuestSupporterGetsResponseViewModel(0, [])));

    private static long NumberOf(JsonElement enemy, string propertyName) =>
        enemy.ValueKind == JsonValueKind.Object
        && enemy.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt64(out var number)
            ? number
            : 0;

    private static JsonNode WithDrops(JsonElement enemy, IReadOnlyList<long> masterQuestDropIds)
    {
        var node = JsonNode.Parse(enemy.GetRawText())?.AsObject() ?? new JsonObject();
        node["masterQuestDropIds"] = new JsonArray([.. masterQuestDropIds.Select(id => JsonValue.Create(id))]);

        return node;
    }
}
