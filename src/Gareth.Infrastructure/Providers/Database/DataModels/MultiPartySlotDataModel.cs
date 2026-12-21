namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record MultiPartySlotDataModel
{
    public string CharacterId { get; init; } = string.Empty;

    public long Score { get; init; }
}
