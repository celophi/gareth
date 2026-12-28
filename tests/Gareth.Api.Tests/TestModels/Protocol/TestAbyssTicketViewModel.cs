namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestAbyssTicketViewModel
{
    public required long MasterAbyssId { get; init; }

    public required int ChallengeCount { get; init; }

    public required int RecoveryChallengeCount { get; init; }

    public required int DailyRecoveryChallengeCount { get; init; }

    public required long LastChallengedAt { get; init; }

    public required long LastRecoveredAt { get; init; }
}
