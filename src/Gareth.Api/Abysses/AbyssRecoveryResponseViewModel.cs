using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Abysses;

public sealed record AbyssRecoveryResponseViewModel(int Code, AbyssTicketStructViewModel UpdatedAbyssTicket, GemStructViewModel UpdatedGem);
