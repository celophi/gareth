using Gareth.Domain.Missions;

namespace Gareth.Api.Protocol.ViewModels;

public sealed record MissionStructViewModel(long MasterMissionId, int Progress, int Status)
{
    public static MissionStructViewModel From(MissionProgress mission) => new(mission.MasterMissionId, mission.Progress, (int)mission.Status);
}
