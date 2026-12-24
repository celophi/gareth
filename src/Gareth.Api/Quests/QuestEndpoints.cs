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
            new QuestStart(request.Payload.MasterQuestChapterId, [.. enemies.Select(QuestEnemyJson.EnemyOf)], request.Payload.IsRetry ?? false)
            {
                BoostItemIds = request.Payload.BoostItemIds ?? [],
                Helpers =
                [
                    .. (request.Payload.FriendSupporters ?? [])
                        .Select(supporter => (
                            UserId: UserId.From(QuestEnemyJson.NumberOf(supporter, "userId")),
                            Attribute: (int)QuestEnemyJson.NumberOf(supporter, "attribute")))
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
            [.. enemies.Select(enemy => QuestEnemyJson.WithDrops(enemy, outcome.Battle))]));
    }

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
            request.Payload.ToQuestPlay() with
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
            Reward = QuestFinishReward.Of(outcome),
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
}
