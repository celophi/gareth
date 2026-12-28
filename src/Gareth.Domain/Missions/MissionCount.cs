using Gareth.Domain.Providers.MasterData;

namespace Gareth.Domain.Missions;

public sealed record MissionCount(int MissionType, long Amount, Func<MissionMasterInfo, bool>? Matches = null, bool KeepsBest = false)
{
    public bool Counts(MissionMasterInfo mission) => mission.Type == MissionType && Amount > 0 && (Matches?.Invoke(mission) ?? true);
}
