using System.Text.Json;

namespace Gareth.Api.Tests.TestModels.Admin;

public sealed record TestPlayerTransferPackage
{
    public required int FormatVersion { get; init; }

    public required long SourceUserId { get; init; }

    public required string? PlayerName { get; init; }

    public required JsonElement Player { get; init; }

    public required string Sha256 { get; init; }
}
