namespace Gareth.Tools.Originals;

public sealed record KnownOriginal(OriginalKind Kind, string Version, string StandardFileName, long Size, string Sha256);
