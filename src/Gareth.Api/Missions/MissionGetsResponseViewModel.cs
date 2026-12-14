using Gareth.Api.Protocol;

namespace Gareth.Api.Missions;

public record MissionGetsResponseViewModel(int Code, IReadOnlyList<object> Missions);
