namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestQuestEpisodeTicketViewModel
{
    public required long MasterQuestEpisodeId { get; init; }

    public required int ConsumedTicketCount { get; init; }

    public required int ChargedTicketCount { get; init; }

    public required int ChargedCount { get; init; }

    public required long LastConsumedAt { get; init; }

    public required long LastChargedAt { get; init; }
}
