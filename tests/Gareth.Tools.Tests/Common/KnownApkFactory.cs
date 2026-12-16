using System.Security.Cryptography;
using Gareth.Tools.Originals;

namespace Gareth.Tools.Tests.Common;

public static class KnownApkFactory
{
    public static KnownApk For(string version, string standardFileName, byte[] contents) =>
        new(version, standardFileName, contents.Length, Convert.ToHexStringLower(SHA256.HashData(contents)));
}
