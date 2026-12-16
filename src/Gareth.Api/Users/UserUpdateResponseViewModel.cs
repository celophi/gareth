using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public record UserUpdateResponseViewModel(
    int Code,
    UserStatusViewModel UserStatus,
    IReadOnlyList<PartyStructViewModel> Parties,
    IReadOnlyList<object> MultiParties,
    IReadOnlyList<object> SupportParties,
    RewardStructViewModel Reward);
