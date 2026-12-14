namespace Gareth.Api.Protocol;

public static class GameHeaders
{
    public const string ContentType = "application/game-body";
    public const string Signature = "x-signature";
    public const string ServerTimestamp = "x-server-timestamp";
    public const string ServerHash = "x-server-hash";
    public const string AssetHash = "x-asset-hash";
    public const string PlayerId = "x-player-id";
}
