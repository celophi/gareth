namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record ManaBoardDataModel
{
    public string CharacterId { get; init; } = string.Empty;

    public List<long> UnlockedPanelIds { get; init; } = [];
}
