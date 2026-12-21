namespace Gareth.Api.Parties;

public sealed record PartySetsRequestViewModel(
    int? PartyId,
    IReadOnlyList<PartyRequestViewModel?>? Parties);
