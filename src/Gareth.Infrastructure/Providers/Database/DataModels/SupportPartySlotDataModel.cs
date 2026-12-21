namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record SupportPartySlotDataModel
{
    public int Attribute { get; init; }

    public string CharacterId { get; init; } = string.Empty;

    public long Score { get; init; }
}
