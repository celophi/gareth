using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Parties;

public sealed record PartySetsResponseViewModel(
    int Code,
    UserStatusViewModel UpdatedUserStatus,
    IReadOnlyList<PartyStructViewModel> UpdatedParties);
