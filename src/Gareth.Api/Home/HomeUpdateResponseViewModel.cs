using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Home;

public sealed record HomeUpdateResponseViewModel(
    int Code,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<GiftStructViewModel> Gifts,
    IReadOnlyList<object> Missions,
    int ReceiveFriendApplicationsCount);
