namespace Gareth.Tools.Tests.Common;

public static class Fixtures
{
    public static byte[] Manifest() => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "AndroidManifest.bin"));
}
