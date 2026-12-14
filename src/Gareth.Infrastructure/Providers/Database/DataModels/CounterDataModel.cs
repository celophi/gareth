namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal record CounterDataModel
{
    public string Id { get; init; } = string.Empty;

    public long Sequence { get; init; }
}
