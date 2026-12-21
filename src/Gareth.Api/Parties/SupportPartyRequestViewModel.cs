namespace Gareth.Api.Parties;

public sealed record SupportPartyRequestViewModel(IReadOnlyList<SupportPartySlotRequestViewModel?>? Slots);
