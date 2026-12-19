namespace Gareth.Domain.Missions;

public sealed record MissionProgress(long MasterMissionId, int Progress, MissionStatus Status);
