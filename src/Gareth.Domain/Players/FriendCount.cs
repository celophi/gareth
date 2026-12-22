using Gareth.Domain.Missions;

namespace Gareth.Domain.Players;

public sealed record FriendCount(int Count) : IReportsMissions<FriendCount>
{
    public IReadOnlyList<MissionProgress> Missions { get; init; } = [];

    public FriendCount WithMissions(IReadOnlyList<MissionProgress> missions) => this with { Missions = missions };
}
