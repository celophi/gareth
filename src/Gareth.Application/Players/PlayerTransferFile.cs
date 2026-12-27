using System.Text.Json;

namespace Gareth.Application.Players;

public sealed record PlayerTransferFile(int FormatVersion, long SourceUserId, string? PlayerName, JsonElement Player, string Sha256)
{
    public const int CurrentFormatVersion = 1;
}
