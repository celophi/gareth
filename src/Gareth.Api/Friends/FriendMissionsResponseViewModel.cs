using Gareth.Api.Protocol.ViewModels;
using Gareth.Domain.Missions;

namespace Gareth.Api.Friends;

public sealed record FriendMissionsResponseViewModel(int Code, IReadOnlyList<MissionStructViewModel> Missions)
{
    public static FriendMissionsResponseViewModel From(IReadOnlyList<MissionProgress> missions) =>
        new(0, [.. missions.Select(MissionStructViewModel.From)]);
}
