using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Home;

public sealed record HomeTalkResponseViewModel(int Code, IReadOnlyList<MissionStructViewModel> Missions);
