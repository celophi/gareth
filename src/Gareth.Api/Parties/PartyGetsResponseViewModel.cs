using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Parties;

public sealed record PartyGetsResponseViewModel(int Code, IReadOnlyList<PartyStructViewModel> Parties);
