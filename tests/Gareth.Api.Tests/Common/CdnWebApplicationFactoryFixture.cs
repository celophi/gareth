using Microsoft.AspNetCore.TestHost;

namespace Gareth.Api.Tests.Common;

public sealed class CdnWebApplicationFactoryFixture : IDisposable
{
    public const string CatalogHash = "0123456789abcdef0123456789abcdef";
    public const string SharedBundle = "11111111111111111111111111111111.bundle";
    public const string EnglishBundle = "22222222222222222222222222222222.bundle";
    public const string AssetPackBundle = "33333333333333333333333333333333.bundle";
    public const string SingleBundleHash = "55555555555555555555555555555555";
    public const string SingleBundle = "66666666666666666666666666666666.bundle";
    public const string OutsideFile = "outside.txt";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"gareth-cdn-{Guid.NewGuid():N}");
    private readonly BehavioralTestContext<Program> _context;

    public CdnWebApplicationFactoryFixture()
    {
        Write(Path.Combine(CdnDirectory, "Android", CatalogHash, "catalog.json"), "catalog");
        Write(Path.Combine(CdnDirectory, "Android", CatalogHash, SharedBundle), "shared bundle");
        Write(Path.Combine(CdnDirectory, "Android", CatalogHash, "en", EnglishBundle), "english bundle");
        Write(Path.Combine(CdnDirectory, "Android", SingleBundleHash, SingleBundle), "single bundle");
        Write(Path.Combine(CdnDirectory, "notices.txt"), "notices");
        Write(Path.Combine(ApkPackDirectory, CatalogHash, AssetPackBundle), "asset pack bundle");
        Write(Path.Combine(ApkPackDirectory, "notices-in-pack.txt"), "pack only");
        Write(Path.Combine(_root, OutsideFile), "outside");

        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Cdn:Directory"] = CdnDirectory;
        arguments["Cdn:ApkPackDirectory"] = ApkPackDirectory;
        _context = new BehavioralTestContext<Program>(arguments);
    }

    public string CdnDirectory => Path.Combine(_root, "cdn");

    public string ApkPackDirectory => Path.Combine(_root, "assetpack");

    public HttpClient CreateClient() => _context.CreateClient();

    public TestServer Server => _context.Server;

    public void Dispose()
    {
        _context.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
