using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Abysses;

public sealed record TestAbyssStartResponseViewModel
{
    public required int Code { get; init; }

    public required TestAbyssViewModel Abyss { get; init; }

    public required TestAbyssTicketViewModel AbyssTicket { get; init; }
}
