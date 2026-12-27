using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Quests;
using Gareth.Application.Coop;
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
        var opening = request.Payload.ToOpening() with
        {
            ApplicationVersion = httpRequest.Headers[GameHeaders.ClientVersion].ToString(),
            AssetHash = protocolOptions.Value.CatalogHash ?? string.Empty,
        };
        var room = await coopService.OpenAsync(httpRequest.PlayerId(), opening, coopOptions.Value.IsOn);

        return new GameResult(QuestMultiRoomResponseViewModel.From(room, coopOptions.Value));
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
        IOptions<CoopOptions> coopOptions)
    {
        var room = await coopService.JoinAsync(httpRequest.PlayerId(), request.Payload.Number);

        return new GameResult(QuestMultiRoomResponseViewModel.From(room, coopOptions.Value));
    }

    private static async Task<GameResult> UpdateAsync(
        GameRequest<QuestMultiUpdateRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<CoopOptions> coopOptions)
    {
        var userId = httpRequest.PlayerId();
        var room = await coopService.UpdateAsync(userId, request.Payload.RoomId(), request.Payload.ToChange(userId.AccountNumber));

        return new GameResult(QuestMultiRoomResponseViewModel.From(room, coopOptions.Value));
    }

    private static async Task<GameResult> StartAsync(
        GameRequest<QuestMultiStartRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService,
        IOptions<GameplayOptions> gameplayOptions)
    {
        var outcome = await coopService.StartAsync(httpRequest.PlayerId(), request.Payload.ToQuestStart(), gameplayOptions.Value.ChargeStamina);

        return new GameResult(new QuestStartResponseViewModel(
            0,
            QuestChapterStructViewModel.From(outcome.Chapter),
            UserStatusStructViewModel.From(outcome.Status),
            [.. outcome.Tickets.Select(QuestEpisodeTicketStructViewModel.From)],
            [],
            [.. (request.Payload.Enemies ?? []).Select(enemy => QuestEnemyJson.WithDrops(enemy, outcome.Battle))]));
    }

    private static async Task<GameResult> FinishAsync(
        GameRequest<QuestFinishRequestViewModel> request,
        HttpRequest httpRequest,
        ICoopService coopService) =>
        new(QuestMultiFinishResponseViewModel.From(await coopService.FinishAsync(httpRequest.PlayerId(), request.Payload.ToQuestPlay())));
}
