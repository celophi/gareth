namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal record BalanceDataModel
{
    public long MasterId { get; init; }

    public int Quantity { get; init; }
}
