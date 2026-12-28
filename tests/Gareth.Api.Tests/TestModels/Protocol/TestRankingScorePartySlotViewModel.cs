namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRankingScorePartySlotViewModel
{
    public required TestRankingUnitViewModel MainCharacter { get; init; }

    public required TestRankingMemoryGemViewModel MainMemoryGem { get; init; }

    public required TestRankingUnitViewModel SubCharacter { get; init; }

    public required TestRankingMemoryGemViewModel SubMemoryGem { get; init; }
}
