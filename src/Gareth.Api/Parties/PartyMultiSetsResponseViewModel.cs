using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;

namespace Gareth.Api.Parties;

public sealed record PartyMultiSetsResponseViewModel(
    int Code,
    UserStatusViewModel UserStatus,
    IReadOnlyList<MultiPartyStructViewModel> MultiParties);
