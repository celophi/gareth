using Gareth.Api.Protocol;
using Gareth.Api.Protocol.ViewModels;
using Gareth.Api.Users;
using Gareth.Domain.Players;

namespace Gareth.Api.Parties;

public sealed record PartyMultiGetsResponseViewModel(int Code, IReadOnlyList<object> MultiParties);
