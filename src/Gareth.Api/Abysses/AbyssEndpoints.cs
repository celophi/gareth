using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Abysses;

namespace Gareth.Api.Abysses;

public static class AbyssEndpoints
{
    public static IEndpointRouteBuilder MapAbyssEndpoints(this IEndpointRouteBuilder app)
    {
        var abyss = app.MapGroup("/api/abyss").WithTags("Abyss");

        abyss.MapPost("/start", StartAsync).WithName("AbyssStart");
        abyss.MapPost("/giveup", GiveUpAsync).WithName("AbyssGiveup");
        abyss.MapPost("/recovery", RecoverAsync).WithName("AbyssRecovery");

        return abyss;
    }

    private static async Task<GameResult> StartAsync(
        GameRequest<AbyssRequestViewModel> request, HttpRequest httpRequest, IAbyssService abyssService)
    {
        var abyss = await abyssService.StartAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterAbyssId ?? 0);

        return new GameResult(new AbyssStartResponseViewModel(0, AbyssStructViewModel.From(abyss), AbyssTicketStructViewModel.From(abyss)));
    }

    private static async Task<GameResult> GiveUpAsync(
        GameRequest<AbyssRequestViewModel> request, HttpRequest httpRequest, IAbyssService abyssService)
    {
        var abyss = await abyssService.GiveUpAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterAbyssId ?? 0);

        return new GameResult(new AbyssGiveupResponseViewModel(0, AbyssStructViewModel.From(abyss), AbyssCharacterStructViewModel.Of(abyss)));
    }

    private static async Task<GameResult> RecoverAsync(
        GameRequest<AbyssRequestViewModel> request, HttpRequest httpRequest, IAbyssService abyssService)
    {
        var (abyss, gems) = await abyssService.RecoverAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.MasterAbyssId ?? 0, Math.Max(request.Payload.Quantity ?? 1, 1));

        return new GameResult(new AbyssRecoveryResponseViewModel(0, AbyssTicketStructViewModel.From(abyss), new GemStructViewModel(0, gems)));
    }
}
