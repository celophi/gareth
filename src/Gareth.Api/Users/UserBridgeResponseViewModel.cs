using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record UserBridgeResponseViewModel(int Code, string Token, IReadOnlyList<MissionStructViewModel> Missions);
