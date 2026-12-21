namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record DataTransferDataModel
{
    public long Number { get; init; }

    public string Code { get; init; } = string.Empty;

    public long IssuedAt { get; init; }

    public string? PasswordHash { get; init; }

    public int FailedTries { get; init; }

    public string? Token { get; init; }

    public string? TransferUuid { get; init; }

    public long? VerifiedAt { get; init; }
}
