using Gareth.Api.Tests.TestModels.Protocol;

namespace Gareth.Api.Tests.TestModels.Abysses;

public sealed record TestAbyssRecoveryResponseViewModel
{
    public required int Code { get; init; }

    public required TestAbyssTicketViewModel UpdatedAbyssTicket { get; init; }

    public required TestGemViewModel UpdatedGem { get; init; }
}
