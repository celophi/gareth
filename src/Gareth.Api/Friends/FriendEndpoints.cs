using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Application.Friends;

namespace Gareth.Api.Friends;

public static class FriendEndpoints
{
    public static IEndpointRouteBuilder MapFriendEndpoints(this IEndpointRouteBuilder app)
    {
        var friend = app.MapGameGroup("/friend").WithTags("Friend");

        friend.MapPost("/gets", GetFriendsAsync).WithName("FriendGets");
        friend.MapPost("/near", GetNearRankAsync).WithName("FriendNear");
        friend.MapPost("/recommend", GetRecommendedAsync).WithName("FriendRecommend");
        friend.MapPost("/search", SearchAsync).WithName("FriendSearch");
        friend.MapPost("/apply", ApplyAsync).WithName("FriendApply");
        friend.MapPost("/delete", RemoveAsync).WithName("FriendDelete");
        friend.MapPost("/application/received", GetReceivedAsync).WithName("FriendApplicationReceived");
        friend.MapPost("/application/sent", GetSentAsync).WithName("FriendApplicationSent");
        friend.MapPost("/application/approve", ApproveAsync).WithName("FriendApplicationApprove");
        friend.MapPost("/application/deny", DenyAsync).WithName("FriendApplicationDeny");
        friend.MapPost("/application/delete", CancelAsync).WithName("FriendApplicationDelete");

        return friend;
    }

    private static async Task<GameResult> GetFriendsAsync(HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendProfilesResponseViewModel.From(await friendService.GetFriendsAsync(httpRequest.PlayerId())));

    private static async Task<GameResult> GetNearRankAsync(HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendProfilesResponseViewModel.From(await friendService.NearRankAsync(httpRequest.PlayerId())));

    private static async Task<GameResult> GetRecommendedAsync(HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendProfilesResponseViewModel.From(await friendService.RecommendAsync(httpRequest.PlayerId())));

    private static async Task<GameResult> SearchAsync(
        GameRequest<FriendTargetRequestViewModel> request, HttpRequest httpRequest, IFriendService friendService) =>
        new(new FriendSearchResponseViewModel(
            0, UserProfileStructViewModel.From(await friendService.SearchAsync(httpRequest.PlayerId(), request.Payload.TargetUserId))));

    private static async Task<GameResult> ApplyAsync(
        GameRequest<FriendTargetRequestViewModel> request, HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendMissionsResponseViewModel.From(await friendService.ApplyAsync(httpRequest.PlayerId(), request.Payload.TargetUserId)));

    private static async Task<GameResult> RemoveAsync(
        GameRequest<FriendTargetRequestViewModel> request, HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendMissionsResponseViewModel.From(await friendService.RemoveAsync(httpRequest.PlayerId(), request.Payload.TargetUserId)));

    private static async Task<GameResult> GetReceivedAsync(HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendApplicationsResponseViewModel.From(await friendService.GetReceivedAsync(httpRequest.PlayerId())));

    private static async Task<GameResult> GetSentAsync(HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendApplicationsResponseViewModel.From(await friendService.GetSentAsync(httpRequest.PlayerId())));

    private static async Task<GameResult> ApproveAsync(
        GameRequest<FriendApplicationRequestViewModel> request, HttpRequest httpRequest, IFriendService friendService) =>
        new(FriendMissionsResponseViewModel.From(await friendService.ApproveAsync(httpRequest.PlayerId(), request.Payload.ApplicationId ?? string.Empty)));

    private static async Task<GameResult> DenyAsync(
        GameRequest<FriendApplicationRequestViewModel> request, HttpRequest httpRequest, IFriendService friendService)
    {
        await friendService.DenyAsync(httpRequest.PlayerId(), request.Payload.ApplicationId ?? string.Empty);

        return new GameResult(new FriendAnswerResponseViewModel(0));
    }

    private static async Task<GameResult> CancelAsync(
        GameRequest<FriendApplicationRequestViewModel> request, HttpRequest httpRequest, IFriendService friendService)
    {
        await friendService.CancelAsync(httpRequest.PlayerId(), request.Payload.ApplicationId ?? string.Empty);

        return new GameResult(new FriendAnswerResponseViewModel(0));
    }
}
