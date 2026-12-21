using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Parties;

public sealed record PartySetsResponseViewModel(
    int Code,
    UserStatusStructViewModel UpdatedUserStatus,
    IReadOnlyList<PartyStructViewModel> UpdatedParties);
