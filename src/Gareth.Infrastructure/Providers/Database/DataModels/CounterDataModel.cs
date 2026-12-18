namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record CounterDataModel
{
    public string Id { get; init; } = string.Empty;

    public long Sequence { get; init; }
}
