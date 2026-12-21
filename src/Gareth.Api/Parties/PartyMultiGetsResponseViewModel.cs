using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Parties;

public sealed record PartyMultiGetsResponseViewModel(int Code, IReadOnlyList<MultiPartyStructViewModel> MultiParties);
