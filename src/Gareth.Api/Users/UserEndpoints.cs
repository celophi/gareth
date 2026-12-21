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
        var player = await giftService.ExtendAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(), request.Payload.UserExtendsType);

        return new GameResult(new UserExtendsResponseViewModel(
            0,
            UserStatusViewModel.From(playerService.StatusOf(player)),
            GemStructViewModel.BalanceOf(player.Gems).Single()));
    }

    private static async Task<GameResult> GetUserAsync(
        GameRequest<UserGetsRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService,
        IRankingService rankingService,
        TimeProvider timeProvider)
    {
        await rankingService.PayRewardsAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());
        var player = await playerService.SignInAsync(httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault());

        return new GameResult(UserGetsResponseViewModel.From(player, playerService, timeProvider.GetUtcNow()));
    }

    private static async Task<GameResult> UpdateUserAsync(
        GameRequest<UserUpdateRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var player = await playerService.UpdateProfileAsync(
            httpRequest.Headers[GameHeaders.PlayerId].FirstOrDefault(),
            new UserUpdate(
                request.Payload.Name,
                request.Payload.Comment,
                request.Payload.Gender is { } gender ? (Gender)gender : null,
                request.Payload.FavoriteMasterCharacterId));

        return new GameResult(new UserUpdateResponseViewModel(
            0,
            UserStatusViewModel.From(playerService.StatusOf(player)),
            [.. player.PartiesOrStarter().Select(PartyStructViewModel.From)],
            [.. player.MultiPartiesOrStarter().Select(MultiPartyStructViewModel.From)],
            [SupportPartyStructViewModel.From(player.SupportSlotsOrStarter())],
            RewardStructViewModel.Empty));
    }
}
