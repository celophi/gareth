using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Api.Users;
using Gareth.Application.Missions;
using Gareth.Application.Players;

namespace Gareth.Api.Home;

public static class HomeEndpoints
{
    public static IEndpointRouteBuilder MapHomeEndpoints(this IEndpointRouteBuilder app)
    {
        var home = app.MapGroup("/api/home").WithTags("Home");

        home.MapPost("/update", UpdateHomeAsync).WithName("HomeUpdate");
        home.MapPost("/talk", TalkAsync).WithName("HomeTalk");

        return home;
    }

    private static async Task<GameResult> UpdateHomeAsync(
        GameRequest<HomeUpdateRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new HomeUpdateResponseViewModel(
            0,
            UserStatusViewModel.From(playerService.StatusOf(player)),
            [.. player.UnreceivedGifts.Select(GiftStructViewModel.From)],
            [],
            0));
    }

    private static async Task<GameResult> TalkAsync(HttpRequest httpRequest, IMissionService missionService)
    {
        var missions = await missionService.TalkAtHomeAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new HomeTalkResponseViewModel(0, [.. missions.Select(MissionStructViewModel.From)]));
    }
}
