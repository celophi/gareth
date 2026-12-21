using Gareth.Api.Protocol;

namespace Gareth.Api.Friends;

public static class FriendEndpoints
{
    private const int UserNotFoundCode = 20000001;

    public static IEndpointRouteBuilder MapFriendEndpoints(this IEndpointRouteBuilder app)
    {
        var friend = app.MapGroup("/api/friend").WithTags("Friend");

        friend.MapPost("/gets", NoProfiles).WithName("FriendGets");
        friend.MapPost("/near", NoProfiles).WithName("FriendNear");
        friend.MapPost("/recommend", NoProfiles).WithName("FriendRecommend");
        friend.MapPost("/search", () => new GameResult(new FriendSearchResponseViewModel(UserNotFoundCode, null))).WithName("FriendSearch");
        friend.MapPost("/application/received", NoApplications).WithName("FriendApplicationReceived");
        friend.MapPost("/application/sent", NoApplications).WithName("FriendApplicationSent");

        return friend;
    }

    private static GameResult NoProfiles() => new(new FriendProfilesResponseViewModel(0, []));

    private static GameResult NoApplications() => new(new FriendApplicationsResponseViewModel(0, []));
}
