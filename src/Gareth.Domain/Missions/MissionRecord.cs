namespace Gareth.Domain.Missions;

public sealed record MissionRecord(long MasterMissionId, long Count, MissionStatus Status)
{
    public bool IsCleared => Status is MissionStatus.Clear or MissionStatus.Received;

    public bool IsReceived => Status == MissionStatus.Received;

    public MissionProgress ToProgress(int goal) => new(MasterMissionId, (int)Math.Min(Count, goal), Status);
}
