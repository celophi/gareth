using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Home;
using Gareth.Application.Missions;

namespace Gareth.Api.Home;

public static class HomeEndpoints
{
    public static IEndpointRouteBuilder MapHomeEndpoints(this IEndpointRouteBuilder app)
    {
        var home = app.MapGameGroup("/home").WithTags("Home");

        home.MapPost("/update", UpdateHomeAsync).WithName("HomeUpdate");
        home.MapPost("/talk", TalkAsync).WithName("HomeTalk");

        return home;
    }

    private static async Task<GameResult> UpdateHomeAsync(
        HttpRequest httpRequest,
        IHomeService homeService)
    {
        var home = await homeService.VisitAsync(httpRequest.PlayerId());

        return new GameResult(new HomeUpdateResponseViewModel(
            0,
            UserStatusStructViewModel.From(home.Status),
            [.. home.Gifts.Select(GiftStructViewModel.From)],
            [],
            home.ReceivedFriendApplications));
    }

    private static async Task<GameResult> TalkAsync(HttpRequest httpRequest, IMissionService missionService)
    {
        var missions = await missionService.TalkAtHomeAsync(httpRequest.PlayerId());

        return new GameResult(new HomeTalkResponseViewModel(0, [.. missions.Select(MissionStructViewModel.From)]));
    }
}
