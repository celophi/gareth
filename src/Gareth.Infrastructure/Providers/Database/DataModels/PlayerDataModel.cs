namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal record PlayerDataModel
{
    public long Number { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Comment { get; init; } = string.Empty;

    public int Gender { get; init; }

    public long FavoriteMasterCharacterId { get; init; }

    public List<long> CompletedTutorialIds { get; init; } = [];

    public long RegisteredAt { get; init; }
}
