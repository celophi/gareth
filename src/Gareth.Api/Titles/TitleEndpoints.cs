using Gareth.Api.Protocol;
using Gareth.Api.Users;
using Gareth.Application.Players;

namespace Gareth.Api.Titles;

public static class TitleEndpoints
{
    public static IEndpointRouteBuilder MapTitleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/title/start", StartAsync).WithTags("Title").WithName("TitleStart");

        return app;
    }

    private static async Task<GameResult> StartAsync(
        GameRequest<TitleStartRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var status = await playerService.GetStatusAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(new TitleStartResponseViewModel(0, UserStatusViewModel.From(status), [], []));
    }
}
