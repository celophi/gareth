using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;

namespace Gareth.Api.Home;

public sealed record HomeUpdateResponseViewModel(
    int Code,
    UserStatusViewModel UserStatus,
    IReadOnlyList<object> Gifts,
    IReadOnlyList<object> Missions,
    int ReceiveFriendApplicationsCount);
