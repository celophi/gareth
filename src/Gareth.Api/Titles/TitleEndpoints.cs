using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Players;

namespace Gareth.Api.Titles;

public static class TitleEndpoints
{
    public static IEndpointRouteBuilder MapTitleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGameGroup("/title").MapPost("/start", StartAsync).WithTags("Title").WithName("TitleStart").WithMetadata(new SignsInMetadata());

        return app;
    }

    private static async Task<GameResult> StartAsync(
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var status = await playerService.GetStatusAsync(httpRequest.PlayerId());

        return new GameResult(new TitleStartResponseViewModel(0, UserStatusStructViewModel.From(status), [], []));
    }
}
