using Gareth.Api.Protocol;
using Gareth.Domain.Players;

namespace Gareth.Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var user = app.MapGroup("/api/user").WithTags("User");

        user.MapPost("/client/id", GetClientIdAsync).WithName("UserClientId");
        user.MapPost("/gets", GetUserAsync).WithName("UserGets");

        return app;
    }

    private static async Task<GameResult> GetClientIdAsync(GameRequest<ClientIdRequestViewModel> request, IPlayerService playerService)
    {
        var player = await playerService.EnrollAsync(request.Payload.XUid);

        return new GameResult(new ClientIdResponseViewModel(0, player.UserId.Value));
    }

    private static async Task<GameResult> GetUserAsync(
        GameRequest<UserGetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.GetAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(UserGetsResponseViewModel.From(player));
    }
}
