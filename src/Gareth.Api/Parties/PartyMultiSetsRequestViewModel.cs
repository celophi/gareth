namespace Gareth.Api.Parties;

public sealed record PartyMultiSetsRequestViewModel(
    int? PartyId,
    IReadOnlyList<MultiPartyRequestViewModel?>? MultiParties,
    string? Hdr);
