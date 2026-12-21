using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Parties;

public sealed record PartyMultiSetsResponseViewModel(
    int Code,
    UserStatusStructViewModel UserStatus,
    IReadOnlyList<MultiPartyStructViewModel> MultiParties);
