namespace Gareth.Api.Tests.TestModels.Protocol;

public sealed record TestRankingUnitViewModel
{
    public required long MasterCharacterId { get; init; }

    public required int Rarity { get; init; }

    public required int Level { get; init; }
}
