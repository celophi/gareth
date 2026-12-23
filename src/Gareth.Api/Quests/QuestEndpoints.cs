using System.Text.Json.Nodes;
using System.Text.Json;
using Gareth.Api.ErrorHandling;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Friends;
using Gareth.Application.Quests;
using Gareth.Application.Rankings;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Quests;

public static class QuestEndpoints
{
    public static IEndpointRouteBuilder MapQuestEndpoints(this IEndpointRouteBuilder app)
    {
        var quest = app.MapGameGroup("/quest").WithTags("Quest");

        quest.MapPost("/start", StartAsync).WithName("QuestStart");
        quest.MapPost("/continue", ContinueAsync).WithName("QuestContinue").WithMetadata(new FinishesBattleMetadata());
        quest.MapPost("/cancel", CancelAsync).WithName("QuestCancel").WithMetadata(new FinishesBattleMetadata());
        quest.MapPost("/finish", FinishAsync).WithName("QuestFinish").WithMetadata(new FinishesBattleMetadata());
        quest.MapPost("/supporter/gets", GetSupportersAsync).WithName("QuestSupporterGets");
        quest.MapPost("/multi/gets", () => new GameResult(new QuestMultiGetsResponseViewModel(0, []))).WithName("QuestMultiGets");
        quest.MapPost("/multi/join", () => new GameResult(new QuestMultiJoinResponseViewModel(ClientErrorCodes.MultiJoinNotFound, null))).WithName("QuestMultiJoin");

        quest.MapPost("/episodeticket/charge", RefuseTries).WithName("QuestEpisodeTicketCharge");
        quest.MapPost("/unlock", RefuseUnlock).WithName("QuestUnlock");

        return quest;
    }

    private static GameResult RefuseTries(GameRequest<QuestEpisodeRequestViewModel> request) =>
        throw new GameException(
            GameErrorType.EpisodeTriesNotForSale,
            $"Tries for quest episode {request.Payload.MasterQuestEpisodeId} cannot be bought.");

    private static GameResult RefuseUnlock(GameRequest<QuestEpisodeRequestViewModel> request) =>
        throw new GameException(
            GameErrorType.EpisodeUnlockUnavailable,
            $"Quest episode {request.Payload.MasterQuestEpisodeId} cannot be unlocked with items.");

    private static async Task<GameResult> StartAsync(
        GameRequest<QuestStartRequestViewModel> request,
        HttpRequest httpRequest,
        IQuestService questService,
        IOptions<GameplayOptions> gameplayOptions)
    {
        var enemies = request.Payload.Enemies ?? [];
        var outcome = await questService.StartAsync(
            httpRequest.PlayerId(),
            new QuestStart(request.Payload.MasterQuestChapterId, [.. enemies.Select(EnemyOf)], request.Payload.IsRetry ?? false)
            {
                BoostItemIds = request.Payload.BoostItemIds ?? [],
                Helpers =
                [
                    .. (request.Payload.FriendSupporters ?? [])
                        .Select(supporter => (UserId: UserId.From(NumberOf(supporter, "userId")), Attribute: (int)NumberOf(supporter, "attribute")))
                        .Where(supporter => supporter.UserId is not null)
                        .Select(supporter => new QuestHelper(supporter.UserId!.AccountNumber, supporter.Attribute)),
                ],
            },
            gameplayOptions.Value.ChargeStamina);

        return new GameResult(new QuestStartResponseViewModel(
            0,
            QuestChapterStructViewModel.From(outcome.Chapter),
            UserStatusStructViewModel.From(outcome.Status),
            [.. outcome.Tickets.Select(QuestEpisodeTicketStructViewModel.From)],
            [],
            [.. enemies.Select(enemy => WithDrops(enemy, outcome.Battle.DropsOf(NumberOf(enemy, "enemyId"))))]));
    }

    private static QuestEnemy EnemyOf(JsonElement enemy) => new(
        NumberOf(enemy, "enemyId"),
        NumberOf(enemy, "masterQuestDropGroupId"),
        NumberOf(enemy, "masterEnemyId"),
        enemy.ValueKind == JsonValueKind.Object && enemy.TryGetProperty("isRandom", out var isRandom) && isRandom.ValueKind == JsonValueKind.True,
        (int)NumberOf(enemy, "appearCount"));

    private static async Task<GameResult> ContinueAsync(HttpRequest httpRequest, IQuestService questService)
    {
        var outcome = await questService.ContinueAsync(httpRequest.PlayerId());

        return new GameResult(new QuestContinueResponseViewModel(
            0, outcome.RemainingContinueCount, new GemStructViewModel(0, outcome.Gems)));
    }

    private static async Task<GameResult> CancelAsync(HttpRequest httpRequest, IQuestService questService)
    {
        await questService.CancelAsync(httpRequest.PlayerId());

        return new GameResult(new QuestCancelResponseViewModel(0));
    }

    private static async Task<GameResult> FinishAsync(
        GameRequest<QuestFinishRequestViewModel> request,
        HttpRequest httpRequest,
        IQuestService questService,
        IRankingService rankingService,
        ILoggerFactory loggerFactory)
    {
        var sentScore = request.Payload.RankingScoreDetail?.ToRankingScore();
        var outcome = await questService.FinishAsync(
            httpRequest.PlayerId(),
            new QuestPlay(
                request.Payload.MasterQuestChapterId,
                request.Payload.IsCleared ?? false,
                request.Payload.ClearTime ?? 0,
                request.Payload.MasterTreasureChestIds ?? [],
                ItemStructViewModel.BalancesOf(request.Payload.ConsumeBattleItems),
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
                (request.Payload.Enemies ?? []).Select(enemy => enemy?.Damage ?? 0).DefaultIfEmpty(0).Max(),
                request.Payload.QuestStage ?? 0)
            {
                RankingScore = sentScore,
            });
        if (sentScore is not null && outcome.Ranking is { } ranking && ranking.Run.Score != sentScore)
        {
            loggerFactory.CreateLogger(typeof(QuestEndpoints)).LogWarning(
                "Player {PlayerId} sent a ranked score the game data does not allow on chapter {ChapterId}: {SentScore}, kept as {KeptScore}",
                httpRequest.PlayerId().Value,
                request.Payload.MasterQuestChapterId,
                sentScore,
                ranking.Run.Score);
        }

        var standing = await rankingService.StandingAfterAsync(outcome.UserId, outcome.RankingEntrant, outcome.Ranking);

        return new GameResult(new QuestFinishResponseViewModel
        {
            Code = 0,
            IsFirstCleared = outcome.IsFirstCleared,
            ClearTimeRank = outcome.ClearTimeRank,
            IsClearTimeRankUp = outcome.IsClearTimeRankUp,
            BonusNormalEventPoint = outcome.EventPoints.RankNormal,
            BonusHardEventPoint = outcome.EventPoints.RankHard,
            SpecialBonusNormalEventPoint = outcome.EventPoints.CharacterNormal,
            SpecialBonusHardEventPoint = outcome.EventPoints.CharacterHard,
            UserExp = outcome.UserExp,
            CharacterExp = outcome.UnitExp,
            UnitExp = outcome.UnitExp,
            Lucre = outcome.Lucre,
            ClearRewardIds = [.. outcome.ClearRewards.Select(reward => reward.MasterRewardId)],
            PartyCharacters = [.. outcome.PartyMembers.Select(QuestPartyCharacterStructViewModel.From)],
            UserStatus = UserStatusStructViewModel.From(outcome.Status),
            QuestChapter = QuestChapterStructViewModel.From(outcome.QuestChapter),
            Reward = RewardStructViewModel.Empty.WithRewards(outcome.Granted).WithGrantedCharacters(outcome.Granted.Characters, outcome.OwnedWeapons) with
            {
                Characters =
                [
                    .. outcome.GrownCharacters.Select(CharacterStructViewModel.From),
                    .. outcome.Granted.Characters.Select(CharacterStructViewModel.From),
                ],
                LinkLevels = [.. outcome.Bonds.LinkLevels.Select(LinkLevelStructViewModel.From)],
                WeaponLevels = [.. (outcome.Granted.Characters.Count > 0 ? outcome.OwnedWeapons.Levels : outcome.Bonds.WeaponLevels)
                    .Select(WeaponLevelStructViewModel.From)],
            },
            WeaponExp = outcome.Bonds.WeaponExp,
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

    private static async Task<GameResult> GetSupportersAsync(
        GameRequest<QuestSupporterGetsRequestViewModel> request,
        HttpRequest httpRequest,
        IFriendService friendService)
    {
        var helpers = await friendService.GetHelpersAsync(httpRequest.PlayerId(), request.Payload.Attribute ?? 0);

        return new GameResult(new QuestSupporterGetsResponseViewModel(0,
            [.. helpers.Select(helper => QuestFriendSupporterStructViewModel.From(helper))]));
    }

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
