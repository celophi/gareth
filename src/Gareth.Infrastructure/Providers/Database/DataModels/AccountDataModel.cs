namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record AccountDataModel
{
    public long Number { get; init; }

    public string Uuid { get; init; } = string.Empty;

    public string DeviceId { get; init; } = string.Empty;

    public string DevicePublicKey { get; init; } = string.Empty;

    public long RegisteredAt { get; init; }
}
