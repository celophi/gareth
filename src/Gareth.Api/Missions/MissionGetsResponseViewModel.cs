using Gareth.Api.Protocol;

namespace Gareth.Api.Missions;

public sealed record MissionGetsResponseViewModel(int Code, IReadOnlyList<object> Missions);
