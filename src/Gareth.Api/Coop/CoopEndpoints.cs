using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Quests;
using Gareth.Application.Coop;
using Gareth.Domain.Coop;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Coop;

public static class CoopEndpoints
{
    public static IEndpointRouteBuilder MapCoopEndpoints(this IEndpointRouteBuilder app)
    {
        var multi = app.MapGameGroup("/quest/multi").WithTags("Coop");

        multi.MapPost("/open", OpenAsync).WithName("QuestMultiOpen");
        multi.MapPost("/gets", GetsAsync).WithName("QuestMultiGets");
        multi.MapPost("/join", JoinAsync).WithName("QuestMultiJoin");
        multi.MapPost("/update", UpdateAsync).WithName("QuestMultiUpdate");
        multi.MapPost("/start", StartAsync).WithName("QuestMultiStart");
        multi.MapPost("/finish", FinishAsync).WithName("QuestMultiFinish").WithMetadata(new FinishesBattleMetadata());

        return multi;
    }

    private static async Task<GameResult> OpenAsync(
        GameRequest<QuestMultiOpenRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<CoopOptions> coopOptions,
        IOptions<GameProtocolOptions> protocolOptions)
    {
        if (!coopOptions.Value.IsOn)
        {
            throw new GameException(GameErrorType.CoopUnavailable, "Co-op is off: set Coop:PhotonAppId to turn it on.");
        }

        var room = await coopService.OpenAsync(httpRequest.PlayerId(), request.Payload.ToOpening() with
        {
            ApplicationVersion = httpRequest.Headers[GameHeaders.ClientVersion].ToString(),
            AssetHash = protocolOptions.Value.CatalogHash ?? string.Empty,
        });

        return RoomResult(room, coopOptions);
    }

    private static async Task<GameResult> GetsAsync(
        GameRequest<QuestMultiGetsRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<CoopOptions> coopOptions)
    {
        var rooms = await coopService.ListAsync(httpRequest.PlayerId(), request.Payload.ChapterOrAny());

        return new GameResult(new QuestMultiGetsResponseViewModel(
            0, [.. rooms.Select(room => QuestMultiRoomStructViewModel.From(room, coopOptions.Value.PhotonAppId ?? string.Empty))]));
    }

    private static async Task<GameResult> JoinAsync(
        GameRequest<QuestMultiJoinRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<CoopOptions> coopOptions) =>
        RoomResult(await coopService.JoinAsync(httpRequest.PlayerId(), request.Payload.Number), coopOptions);

    private static async Task<GameResult> UpdateAsync(
        GameRequest<QuestMultiUpdateRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<CoopOptions> coopOptions)
    {
        var sent = request.Payload.Room
            ?? throw new GameException(GameErrorType.CoopRoomGone, "The update names no co-op room.");
        var userId = httpRequest.PlayerId();
        var room = await coopService.UpdateAsync(userId, sent.QuestMultiRoomId ?? string.Empty, sent.ToChange(userId.AccountNumber));

        return RoomResult(room, coopOptions);
    }

    private static async Task<GameResult> StartAsync(
        GameRequest<QuestMultiStartRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<GameplayOptions> gameplayOptions)
    {
        var enemies = request.Payload.Enemies ?? [];
        var outcome = await coopService.StartAsync(
            httpRequest.PlayerId(),
            new QuestStart(request.Payload.MasterQuestChapterId, [.. enemies.Select(QuestEnemyJson.EnemyOf)], request.Payload.IsRetry ?? false)
            {
                BoostItemIds = request.Payload.BoostItemIds ?? [],
                CoopRoomId = request.Payload.QuestMultiRoomId ?? string.Empty,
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

    private static async Task<GameResult> FinishAsync(
        GameRequest<QuestFinishRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService) =>
        new(QuestMultiFinishResponseViewModel.From(await coopService.FinishAsync(httpRequest.PlayerId(), request.Payload.ToQuestPlay())));

    private static GameResult RoomResult(CoopRoom room, IOptions<CoopOptions> coopOptions) =>
        new(new QuestMultiRoomResponseViewModel(0, QuestMultiRoomStructViewModel.From(room, coopOptions.Value.PhotonAppId ?? string.Empty)));
}
