using Gareth.Api.Protocol;
using Gareth.Application.Players;

namespace Gareth.Api.Staminas;

public static class StaminaEndpoints
{
    public static IEndpointRouteBuilder MapStaminaEndpoints(this IEndpointRouteBuilder app)
    {
        var stamina = app.MapGameGroup("/stamina").WithTags("Stamina");

        stamina.MapPost("/recovery", RecoverAsync).WithName("StaminaRecovery");
        stamina.MapPost("/event/recovery", RecoverEventAsync).WithName("StaminaEventRecovery");

        return stamina;
    }

    private static async Task<GameResult> RecoverAsync(
        GameRequest<StaminaRecoveryRequestViewModel> request, HttpRequest httpRequest, IPlayerService playerService)
    {
        var outcome = await playerService.RecoverStaminaAsync(httpRequest.PlayerId(), request.Payload.ToRecovery(isEvent: false));

        return new GameResult(StaminaRecoveryResponseViewModel.From(outcome));
    }

    private static async Task<GameResult> RecoverEventAsync(
        GameRequest<StaminaRecoveryRequestViewModel> request, HttpRequest httpRequest, IPlayerService playerService)
    {
        var outcome = await playerService.RecoverStaminaAsync(httpRequest.PlayerId(), request.Payload.ToRecovery(isEvent: true));

        return new GameResult(StaminaRecoveryResponseViewModel.From(outcome));
    }
}
