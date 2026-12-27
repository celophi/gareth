using System.Text.Json;

namespace Gareth.Application.Operations;

public sealed record PlayerTransferData(int FormatVersion, long SourceUserId, string? PlayerName, JsonElement Player, string Sha256);
