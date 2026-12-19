using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Missions;

public sealed record MissionGetsResponseViewModel(int Code, IReadOnlyList<MissionStructViewModel> Missions);
