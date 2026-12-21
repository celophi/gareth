using Gareth.Api.Protocol;
using Gareth.Application.Players;
using Gareth.Domain.Staminas;

namespace Gareth.Api.Staminas;

public static class StaminaEndpoints
{
    private const int GemRecoveryType = 1;

    public static IEndpointRouteBuilder MapStaminaEndpoints(this IEndpointRouteBuilder app)
    {
        var stamina = app.MapGroup("/api/stamina").WithTags("Stamina");

        stamina.MapPost("/recovery", RecoverAsync).WithName("StaminaRecovery");
        stamina.MapPost("/event/recovery", RecoverEventAsync).WithName("StaminaEventRecovery");

        return stamina;
    }

    private static Task<GameResult> RecoverAsync(
        GameRequest<StaminaRecoveryRequestViewModel> request, HttpRequest httpRequest, IPlayerService playerService) =>
        RecoverStaminaAsync(request.Payload, false, httpRequest, playerService);

    private static Task<GameResult> RecoverEventAsync(
        GameRequest<StaminaRecoveryRequestViewModel> request, HttpRequest httpRequest, IPlayerService playerService) =>
        RecoverStaminaAsync(request.Payload, true, httpRequest, playerService);

    private static async Task<GameResult> RecoverStaminaAsync(
        StaminaRecoveryRequestViewModel payload, bool isEvent, HttpRequest httpRequest, IPlayerService playerService)
    {
        var outcome = await playerService.RecoverStaminaAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            new StaminaRecovery(isEvent, payload.StaminaRecoveryType == GemRecoveryType, payload.MasterItemId ?? 0, payload.Quantity ?? 0));

        return new GameResult(StaminaRecoveryResponseViewModel.From(outcome));
    }
}
