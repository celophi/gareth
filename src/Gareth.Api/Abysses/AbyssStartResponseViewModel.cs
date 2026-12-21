using Gareth.Api.Protocol.ViewModels;

namespace Gareth.Api.Abysses;

public sealed record AbyssStartResponseViewModel(int Code, AbyssStructViewModel Abyss, AbyssTicketStructViewModel AbyssTicket);
