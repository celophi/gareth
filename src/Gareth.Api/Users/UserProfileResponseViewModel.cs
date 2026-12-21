using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record UserProfileResponseViewModel(
    int Code,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<WeaponLevelStructViewModel> WeaponLevels);
