namespace Gareth.Api.Missions;

public sealed record MissionReceiveRequestViewModel(IReadOnlyList<long>? MasterMissionIds);
