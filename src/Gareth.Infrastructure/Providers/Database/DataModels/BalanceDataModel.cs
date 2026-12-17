namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record BalanceDataModel
{
    public long MasterId { get; init; }

    public int Quantity { get; init; }
}
