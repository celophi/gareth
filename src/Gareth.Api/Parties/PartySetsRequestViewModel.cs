using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Parties;

public record PartySetsRequestViewModel(
    int? PartyId,
    IReadOnlyList<PartyRequestViewModel>? Parties,
    string? Hdr);
