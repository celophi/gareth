namespace Gareth.Domain.Missions;

public interface IReportsMissions<out T>
{
    T WithMissions(IReadOnlyList<MissionProgress> missions);
}
