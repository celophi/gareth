using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Gifts;
using Gareth.Application.Players;
using Gareth.Application.Rankings;
using Gareth.Domain.Players;

namespace Gareth.Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var user = app.MapGroup("/api/user").WithTags("User");

        user.MapPost("/client/id", GetClientIdAsync).WithName("UserClientId").WithMetadata(new SentBeforeClockSyncMetadata());
        user.MapPost("/gets", GetUserAsync).WithName("UserGets");
        user.MapPost("/update", UpdateUserAsync).WithName("UserUpdate");
        user.MapPost("/extends", ExtendAsync).WithName("UserExtends");
        user.MapPost("/bridge", () => new GameResult(new UserBridgeResponseViewModel(0, string.Empty, []))).WithName("UserBridge");

        return app;
    }

    private static async Task<GameResult> GetClientIdAsync(
        GameRequest<ClientIdRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.EnrollAsync(request.Payload.XUid, GameSender.AccountNumberOf(httpRequest));

        return new GameResult(new ClientIdResponseViewModel(0, player.UserId.Value));
    }

    private static async Task<GameResult> ExtendAsync(
        GameRequest<UserExtendsRequestViewModel> request,
        HttpRequest httpRequest,
        IGiftService giftService,
        IPlayerService playerService)
    {
        var player = await giftService.ExtendAsync(httpRequest.PlayerId(), request.Payload.UserExtendsType);

        return new GameResult(new UserExtendsResponseViewModel(
            0,
            UserStatusStructViewModel.From(playerService.StatusOf(player)),
            GemStructViewModel.BalanceOf(player.Gems).Single()));
    }

    private static async Task<GameResult> GetUserAsync(
        HttpRequest httpRequest,
        IPlayerService playerService,
        IRankingService rankingService,
        TimeProvider timeProvider)
    {
        await rankingService.PayRewardsAsync(httpRequest.PlayerId());
        var player = await playerService.SignInAsync(httpRequest.PlayerId());

        return new GameResult(UserGetsResponseViewModel.From(player, playerService, timeProvider.GetUtcNow()));
    }

    private static async Task<GameResult> UpdateUserAsync(
        GameRequest<UserUpdateRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.UpdateProfileAsync(
            httpRequest.PlayerId(),
            new UserUpdate(
                request.Payload.Name,
                request.Payload.Comment,
                request.Payload.Gender is { } gender ? (Gender)gender : null,
                request.Payload.FavoriteMasterCharacterId));

        return new GameResult(new UserUpdateResponseViewModel(
            0,
            UserStatusStructViewModel.From(playerService.StatusOf(player)),
            [.. player.PartiesOrStarter().Select(PartyStructViewModel.From)],
            [.. player.MultiPartiesOrStarter().Select(MultiPartyStructViewModel.From)],
            [SupportPartyStructViewModel.From(player.SupportSlotsOrStarter())],
            RewardStructViewModel.Empty));
    }
}
