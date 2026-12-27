namespace Gareth.Tools.Patching;

public sealed record PatchSettings(ServerAddress Server, string ResponsePublicKey, int BingoTower = 2);
