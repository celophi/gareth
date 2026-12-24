namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record CoopRoomHostDataModel
{
    public long Number { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Level { get; init; }

    public long MasterUserTitleId { get; init; }

    public long MasterCharacterId { get; init; }

    public int CharacterLevel { get; init; }

    public int CharacterRarity { get; init; }
}
