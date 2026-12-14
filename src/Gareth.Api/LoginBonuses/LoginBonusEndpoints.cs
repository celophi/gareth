using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.LoginBonuses;

public static class LoginBonusEndpoints
{
    public static IEndpointRouteBuilder MapLoginBonusEndpoints(this IEndpointRouteBuilder app)
    {
        var loginBonus = app.MapGroup("/api/loginbonus").WithTags("LoginBonus");

        loginBonus.MapPost("/receive", ReceiveAsync).WithName("LoginBonusReceive");

        return loginBonus;
    }

    private static Task<GameResult> ReceiveAsync(GameRequest<LoginBonusReceiveRequestViewModel> request) =>
        Task.FromResult(new GameResult(new LoginBonusReceiveResponseViewModel(
            0,
            [],
            RewardStructViewModel.Empty)));
}
