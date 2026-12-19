using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.LoginBonuses;

namespace Gareth.Api.LoginBonuses;

public static class LoginBonusEndpoints
{
    public static IEndpointRouteBuilder MapLoginBonusEndpoints(this IEndpointRouteBuilder app)
    {
        var loginBonus = app.MapGroup("/api/loginbonus").WithTags("LoginBonus");

        loginBonus.MapPost("/receive", ReceiveAsync).WithName("LoginBonusReceive");

        return loginBonus;
    }

    private static async Task<GameResult> ReceiveAsync(
        GameRequest<LoginBonusReceiveRequestViewModel> request,
        HttpRequest httpRequest,
        ILoginBonusService loginBonusService)
    {
        var receipt = await loginBonusService.ReceiveAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            httpRequest.HttpContext.Features.Get<RequestRegion>()?.Region);

        return new GameResult(new LoginBonusReceiveResponseViewModel(
            0,
            [.. receipt.UpdatedLoginBonuses.Select(LoginBonusStructViewModel.From)],
            RewardStructViewModel.Empty.WithRewards(receipt.Rewards)));
    }
}
