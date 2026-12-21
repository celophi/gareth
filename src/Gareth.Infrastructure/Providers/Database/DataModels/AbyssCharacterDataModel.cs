namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record AbyssCharacterDataModel
{
    public string CharacterId { get; init; } = string.Empty;

    public long MasterCharacterId { get; init; }

    public int UseCount { get; init; }
}
