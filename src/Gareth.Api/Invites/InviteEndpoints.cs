using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Invites;

namespace Gareth.Api.Invites;

public static class InviteEndpoints
{
    public static IEndpointRouteBuilder MapInviteEndpoints(this IEndpointRouteBuilder app)
    {
        var invite = app.MapGameGroup("/invite").WithTags("Invite");

        invite.MapPost("/code", GetCodeAsync).WithName("InviteCode");
        invite.MapPost("/register", RegisterAsync).WithName("InviteRegister");

        return invite;
    }

    private static async Task<GameResult> GetCodeAsync(
        GameRequest<InviteCodeRequestViewModel> request, HttpRequest httpRequest, IInviteService inviteService) =>
        new(InviteCodeResponseViewModel.From(
            await inviteService.GetCodeAsync(httpRequest.PlayerId(), request.Payload.MasterInviteId)));

    private static async Task<GameResult> RegisterAsync(
        GameRequest<InviteRegisterRequestViewModel> request, HttpRequest httpRequest, IInviteService inviteService) =>
        new(new InviteRegisterResponseViewModel(
            0,
            RewardStructViewModel.Empty.WithRewards(
                await inviteService.RegisterAsync(httpRequest.PlayerId(), request.Payload.InviteCode))));
}
