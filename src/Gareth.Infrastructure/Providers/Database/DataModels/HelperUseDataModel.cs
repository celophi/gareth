namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record HelperUseDataModel
{
    public long Friend { get; init; }

    public int Count { get; init; }

    public long LastUsedAt { get; init; }
}
