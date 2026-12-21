using System.Text.Json.Nodes;
using System.Text.Json;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Api.Users;
using Gareth.Application.Players;
using Gareth.Application.Rankings;
using Gareth.Domain.Inventories;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Quests;

public static class QuestEndpoints
{
    public static IEndpointRouteBuilder MapQuestEndpoints(this IEndpointRouteBuilder app)
    {
        var quest = app.MapGroup("/api/quest").WithTags("Quest");

        quest.MapPost("/start", StartAsync).WithName("QuestStart");
        quest.MapPost("/continue", ContinueAsync).WithName("QuestContinue");
        quest.MapPost("/cancel", CancelAsync).WithName("QuestCancel");
        quest.MapPost("/finish", FinishAsync).WithName("QuestFinish");
        quest.MapPost("/supporter/gets", GetSupportersAsync).WithName("QuestSupporterGets");
        quest.MapPost("/multi/gets", () => new GameResult(new QuestMultiGetsResponseViewModel(0, []))).WithName("QuestMultiGets");
        quest.MapPost("/multi/join", () => new GameResult(new QuestMultiJoinResponseViewModel(MultiJoinNotFoundCode, null))).WithName("QuestMultiJoin");

        return quest;
    }

    private static async Task<GameResult> StartAsync(
        GameRequest<QuestStartRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService,
        IOptions<GameplayOptions> gameplayOptions)
    {
        var enemies = request.Payload.Enemies ?? [];
        var (player, chapter, battle) = await playerService.StartQuestAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            request.Payload.MasterQuestChapterId,
            [.. enemies.Select(enemy => new QuestEnemy(NumberOf(enemy, "enemyId"), NumberOf(enemy, "masterQuestDropGroupId")))],
            request.Payload.IsRetry ?? false,
            gameplayOptions.Value.ChargeStamina);

        return new GameResult(new QuestStartResponseViewModel(
            0,
            QuestChapterStructViewModel.From(chapter),
            UserStatusViewModel.From(playerService.StatusOf(player)),
            [.. playerService.TicketsOf(player, chapter.MasterQuestEpisodeId).Select(QuestEpisodeTicketStructViewModel.From)],
            [],
            [.. enemies.Select(enemy => WithDrops(enemy, battle.DropsOf(NumberOf(enemy, "enemyId"))))]));
    }

    private static async Task<GameResult> ContinueAsync(HttpRequest httpRequest, IPlayerService playerService)
    {
        var outcome = await playerService.ContinueQuestAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new QuestContinueResponseViewModel(
            0, outcome.RemainingContinueCount, new GemStructViewModel(0, outcome.Gems)));
    }

    private static async Task<GameResult> CancelAsync(HttpRequest httpRequest, IPlayerService playerService)
    {
        await playerService.CancelQuestAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new QuestCancelResponseViewModel(0));
    }

    private static async Task<GameResult> FinishAsync(
        GameRequest<QuestFinishRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService,
        IRankingService rankingService)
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
                ],
                request.Payload.IsIgnoreExp ?? false,
                (request.Payload.Characters ?? []).Sum(character => character?.DeadCount ?? 0),
                (request.Payload.Skills ?? []).Sum(skill => skill?.Count ?? 0),
                (request.Payload.SpecialAttacks ?? []).Sum(specialAttack => specialAttack?.Count ?? 0),
                request.Payload.ComboMaxCount ?? 0,
                (request.Payload.Enemies ?? []).Sum(enemy => enemy?.Damage ?? 0),
                request.Payload.QuestStage ?? 0)
            {
                RankingScore = request.Payload.RankingScoreDetail?.ToRankingScore(),
            });
        var standing = await rankingService.StandingAfterAsync(outcome.Player, outcome.Ranking);

        return new GameResult(new QuestFinishResponseViewModel
        {
            Code = 0,
            IsFirstCleared = outcome.IsFirstCleared,
            UserExp = outcome.UserExp,
            CharacterExp = outcome.UnitExp,
            UnitExp = outcome.UnitExp,
            Lucre = outcome.Lucre,
            ClearRewardIds = [.. outcome.ClearRewards.Select(reward => reward.MasterRewardId)],
            PartyCharacters = [.. outcome.PartyMembers.Select(QuestPartyCharacterStructViewModel.From)],
            UserStatus = UserStatusViewModel.From(playerService.StatusOf(outcome.Player)),
            QuestChapter = QuestChapterStructViewModel.From(outcome.QuestChapter),
            Reward = RewardStructViewModel.Empty.WithRewards(outcome.Granted) with
            {
                Characters = [.. outcome.GrownCharacters.Select(character =>
                    CharacterStructViewModel.From(character, outcome.Player))],
            },
            DropRewardIds = outcome.DropRewardIds,
            TowerClearRewardIds = outcome.TowerClearRewardIds,
            AbyssClearRewardIds = outcome.AbyssClearRewardIds,
            Abyss = QuestFinishAbyssStructViewModel.From(outcome.Abyss),
            ClearQuestMissionIds = outcome.NewQuestMissionIds,
            MasterMemoryGemId = outcome.MasterMemoryGemId,
            Missions = [.. outcome.Missions.Select(MissionStructViewModel.From)],
            Ranking = QuestFinishRankingStructViewModel.From(standing),
            Tickets = [.. outcome.Tickets.Select(QuestEpisodeTicketStructViewModel.From)],
        });
    }

    private const int MultiJoinNotFoundCode = 11010001;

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
