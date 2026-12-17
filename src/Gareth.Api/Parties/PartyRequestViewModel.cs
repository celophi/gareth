using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Parties;

public sealed record PartyRequestViewModel(
    int PartyId,
    IReadOnlyList<PartySlotRequestViewModel>? Slots,
    IReadOnlyList<long>? MasterItemIds,
    long? MasterUserTitleId,
    long? MasterUserTitleIdForEfficacy,
    long? Score);
