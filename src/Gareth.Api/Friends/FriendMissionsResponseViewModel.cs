using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Friends;

public sealed record FriendMissionsResponseViewModel(int Code, IReadOnlyList<MissionStructViewModel> Missions);
