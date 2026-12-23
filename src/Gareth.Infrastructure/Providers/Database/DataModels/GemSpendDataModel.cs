namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record GemSpendDataModel
{
    public int Amount { get; init; }

    public string Purpose { get; init; } = string.Empty;

    public long SpentAt { get; init; }
}
