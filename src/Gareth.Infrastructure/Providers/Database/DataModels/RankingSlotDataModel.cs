namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record RankingSlotDataModel
{
    public RankingUnitDataModel MainCharacter { get; init; } = new();

    public RankingUnitDataModel MainMemoryGem { get; init; } = new();

    public RankingUnitDataModel SubCharacter { get; init; } = new();

    public RankingUnitDataModel SubMemoryGem { get; init; } = new();
}
