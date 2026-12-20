using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Missions;

namespace Gareth.Api.Missions;

public static class MissionEndpoints
{
    public static IEndpointRouteBuilder MapMissionEndpoints(this IEndpointRouteBuilder app)
    {
        var mission = app.MapGroup("/api/mission").WithTags("Mission");

        mission.MapPost("/gets", GetMissionsAsync).WithName("MissionGets");
        mission.MapPost("/receive", ReceiveMissionsAsync).WithName("MissionReceive");

        app.MapGroup("/api/bingomission").WithTags("Mission")
            .MapPost("/receive", ReceiveBingoMissionsAsync).WithName("BingoMissionReceive");

        return mission;
    }

    private static async Task<GameResult> GetMissionsAsync(HttpRequest httpRequest, IMissionService missionService)
    {
        var missions = await missionService.GetsAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new MissionGetsResponseViewModel(0, [.. missions.Select(MissionStructViewModel.From)]));
    }

    private static async Task<GameResult> ReceiveMissionsAsync(
        GameRequest<MissionReceiveRequestViewModel> request,
        HttpRequest httpRequest,
        IMissionService missionService)
    {
        var receipt = await missionService.ReceiveAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterMissionIds ?? []);

        return new GameResult(MissionReceiveResponseViewModel.From(receipt));
    }

    private static async Task<GameResult> ReceiveBingoMissionsAsync(
        GameRequest<BingoMissionReceiveRequestViewModel> request,
        HttpRequest httpRequest,
        IMissionService missionService)
    {
        var receipt = await missionService.ReceiveBingoSheetAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterBingoMissionSheetId);

        return new GameResult(BingoMissionReceiveResponseViewModel.From(receipt));
    }
}
