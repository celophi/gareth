using System.Text.Json;

namespace Gareth.Shared;

public sealed record PlayerTransferPackage(int FormatVersion, long SourceUserId, string? PlayerName, JsonElement Player)
{
    public const int MaxFileMegabytes = 21;

    public const int MaxFileBytes = MaxFileMegabytes * 1024 * 1024;

    public required string Sha256 { get; init; }
}
