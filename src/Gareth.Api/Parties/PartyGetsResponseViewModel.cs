using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;

namespace Gareth.Api.Parties;

public sealed record PartyGetsResponseViewModel(int Code, IReadOnlyList<PartyStructViewModel> Parties);
