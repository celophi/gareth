using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Missions;

public static class MissionEndpoints
{
    public static IEndpointRouteBuilder MapMissionEndpoints(this IEndpointRouteBuilder app)
    {
        var mission = app.MapGroup("/api/mission").WithTags("Mission");

        mission.MapPost("/gets", GetMissionsAsync).WithName("MissionGets");

        app.MapGroup("/api/bingomission").WithTags("Mission")
            .MapPost("/receive", ReceiveBingoMissionsAsync).WithName("BingoMissionReceive");

        return mission;
    }

    private static Task<GameResult> GetMissionsAsync() =>
        Task.FromResult(new GameResult(new MissionGetsResponseViewModel(0, [])));

    private static Task<GameResult> ReceiveBingoMissionsAsync() =>
        Task.FromResult(new GameResult(new BingoMissionReceiveResponseViewModel(
            0, [], [], RewardStructViewModel.Empty, RewardStructViewModel.Empty, [])));
}
