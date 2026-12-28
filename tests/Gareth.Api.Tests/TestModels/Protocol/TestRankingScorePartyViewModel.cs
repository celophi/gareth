namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRankingScorePartyViewModel
{
    public required IReadOnlyList<TestRankingScorePartySlotViewModel> Slots { get; init; }
}
