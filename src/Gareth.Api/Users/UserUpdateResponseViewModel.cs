using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Users;

public sealed record UserUpdateResponseViewModel(
    int Code,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<PartyStructViewModel> Parties,
    IReadOnlyList<MultiPartyStructViewModel> MultiParties,
    IReadOnlyList<SupportPartyStructViewModel> SupportParties,
    RewardStructViewModel Reward);
