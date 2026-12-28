namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRankingMemoryGemViewModel
{
    public required long MasterMemoryGemId { get; init; }

    public required int Rarity { get; init; }

    public required int Level { get; init; }
}
