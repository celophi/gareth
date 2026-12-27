using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Protocol;
using Gareth.Application.Characters;
using Gareth.Application.Gifts;
using Gareth.Application.Identity;
using Gareth.Application.Missions;
using Gareth.Application.Players;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var user = app.MapGameGroup("/user").WithTags("User");

        user.MapPost("/client/id", GetClientIdAsync).WithName("UserClientId").WithMetadata(new SentBeforeClockSyncMetadata());
        user.MapPost("/gets", GetUserAsync).WithName("UserGets");
        user.MapPost("/update", UpdateUserAsync).WithName("UserUpdate");
        user.MapPost("/extends", ExtendAsync).WithName("UserExtends");
        user.MapPost("/bridge", OpenEmailRegistrationAsync).WithName("UserBridge");
        user.MapPost("/linklevel/receive", ReceiveLinkLevelAsync).WithName("UserLinkLevelReceive");
        user.MapPost("/linklevel/receiveall", ReceiveAllLinkLevelsAsync).WithName("UserLinkLevelReceiveAll");
        user.MapPost("/linklevel/sets", ConfirmLinkLevelsAsync).WithName("UserLinkLevelSets");
        user.MapPost("/delete", DeleteAsync).WithName("UserDelete");
        user.MapPost("/code", EnterSerialCode).WithName("UserCode");
        user.MapPost("/profile", GetProfileAsync).WithName("UserProfile");

        return app;
    }

    private static async Task<GameResult> OpenEmailRegistrationAsync(HttpRequest httpRequest, IMissionService missionService)
    {
        var missions = await missionService.OpenEmailRegistrationAsync(httpRequest.PlayerId());

        return new GameResult(new UserBridgeResponseViewModel(0, string.Empty, [.. missions.Select(MissionStructViewModel.From)]));
    }

    private static async Task<GameResult> ReceiveLinkLevelAsync(
        GameRequest<LinkLevelReceiveRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService) =>
        new(LinkLevelReceiveResponseViewModel.From(
            await characterService.ReceiveLinkLevelsAsync(httpRequest.PlayerId(), request.Payload.MasterIdentityId)));

    private static async Task<GameResult> ReceiveAllLinkLevelsAsync(HttpRequest httpRequest, ICharacterService characterService) =>
        new(LinkLevelReceiveAllResponseViewModel.From(await characterService.ReceiveLinkLevelsAsync(httpRequest.PlayerId(), null)));

    private static async Task<GameResult> ConfirmLinkLevelsAsync(
        GameRequest<LinkLevelSetsRequestViewModel> request,
        HttpRequest httpRequest,
        ICharacterService characterService)
    {
        var confirmed = await characterService.ConfirmLinkLevelsAsync(
            httpRequest.PlayerId(),
            [.. (request.Payload.LinkLevels ?? []).OfType<LinkLevelStructViewModel>().Where(level => level.IsConfirmed).Select(level => level.MasterIdentityId)]);

        return new GameResult(new LinkLevelSetsResponseViewModel(0, [.. confirmed.Select(LinkLevelStructViewModel.From)]));
    }

    private static async Task<GameResult> DeleteAsync(HttpRequest httpRequest, IIdentityService identityService)
    {
        await identityService.UnlinkAsync(httpRequest.PlayerId().AccountNumber);

        return new GameResult(new UserDeleteResponseViewModel(0));
    }

    private static GameResult EnterSerialCode(GameRequest<UserCodeRequestViewModel> request) =>
        throw new GameException(GameErrorType.SerialCodeNotFound, $"Serial code '{request.Payload.Id}' does not exist.");

    private static async Task<GameResult> GetProfileAsync(
        GameRequest<UserProfileRequestViewModel> request,
        IPlayerService playerService)
    {
        var profile = await playerService.GetProfileAsync(request.Payload.TargetUserId);

        return new GameResult(new UserProfileResponseViewModel(
            0,
            UserStatusStructViewModel.From(profile.Status),
            [.. profile.WeaponLevels.Select(WeaponLevelStructViewModel.From)]));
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
        IGiftService giftService)
    {
        var (status, gems) = await giftService.ExtendAsync(httpRequest.PlayerId(), request.Payload.UserExtendsType);

        return new GameResult(new UserExtendsResponseViewModel(
            0,
            UserStatusStructViewModel.From(status),
            GemStructViewModel.BalanceOf(gems).Single()));
    }

    private static async Task<GameResult> GetUserAsync(
        HttpRequest httpRequest,
        IPlayerService playerService,
        IOptions<GameProtocolOptions> protocolOptions)
    {
        var save = await playerService.SignInAsync(httpRequest.PlayerId());

        return new GameResult(UserGetsResponseViewModel.From(save, protocolOptions.Value.CatalogHash));
    }

    private static async Task<GameResult> UpdateUserAsync(
        GameRequest<UserUpdateRequestViewModel> request,
        HttpRequest httpRequest,
        IPlayerService playerService)
    {
        var (status, parties) = await playerService.UpdateProfileAsync(
            httpRequest.PlayerId(),
            new UserUpdate(
                request.Payload.Name,
                request.Payload.Comment,
                (Gender?)request.Payload.Gender,
                request.Payload.FavoriteMasterCharacterId));

        return new GameResult(new UserUpdateResponseViewModel(
            0,
            UserStatusStructViewModel.From(status),
            [.. parties.Parties.Select(PartyStructViewModel.From)],
            [.. parties.MultiParties.Select(MultiPartyStructViewModel.From)],
            [SupportPartyStructViewModel.From(parties.SupportSlots)],
            RewardStructViewModel.Empty));
    }
}
