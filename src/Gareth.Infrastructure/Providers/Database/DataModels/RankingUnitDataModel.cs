namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record RankingUnitDataModel
{
    public long MasterId { get; init; }

    public int Rarity { get; init; }

    public int Level { get; init; }
}
