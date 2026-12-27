using Gareth.Application.Friends;

namespace Gareth.Api.Friends;

public sealed record FriendApplicationsResponseViewModel(int Code, IReadOnlyList<FriendApplicationStructViewModel> Applications)
{
    public static FriendApplicationsResponseViewModel From(IReadOnlyList<FriendApplication> applications) =>
        new(0, [.. applications.Select(FriendApplicationStructViewModel.From)]);
}
