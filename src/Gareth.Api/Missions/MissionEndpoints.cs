using Gareth.Api.Protocol;

namespace Gareth.Api.Missions;

public static class MissionEndpoints
{
    public static IEndpointRouteBuilder MapMissionEndpoints(this IEndpointRouteBuilder app)
    {
        var mission = app.MapGroup("/api/mission").WithTags("Mission");

        mission.MapPost("/gets", GetMissionsAsync).WithName("MissionGets");

        return mission;
    }

    private static Task<GameResult> GetMissionsAsync() =>
        Task.FromResult(new GameResult(new MissionGetsResponseViewModel(0, [])));
}
