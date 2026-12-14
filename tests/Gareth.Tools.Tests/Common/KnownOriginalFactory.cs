using System.Security.Cryptography;
using System.Text;
using Gareth.Tools.Originals;

namespace Gareth.Tools.Tests.Common;

public static class KnownOriginalFactory
{
    public static KnownOriginal For(OriginalKind kind, string version, string standardFileName, string contents) =>
        new(
            kind,
            version,
            standardFileName,
            Encoding.UTF8.GetByteCount(contents),
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(contents))));
}
