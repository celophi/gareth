namespace Gareth.Api.Tests.Common;

public sealed class CdnWebApplicationFactoryFixture : WebApplicationFactoryFixture, IDisposable
{
    public const string CatalogHash = "0123456789abcdef0123456789abcdef";
    public const string SharedBundle = "11111111111111111111111111111111.bundle";
    public const string EnglishBundle = "22222222222222222222222222222222.bundle";
    public const string AssetPackBundle = "33333333333333333333333333333333.bundle";
    public const string RenamedBundleHash = "55555555555555555555555555555555";
    public const string RenamedBundle = "66666666666666666666666666666666.bundle";
    public const string OutsideFile = "outside.txt";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"gareth-cdn-{Guid.NewGuid():N}");

    public CdnWebApplicationFactoryFixture()
    {
        Write(Path.Combine(CdnDirectory, "Android", CatalogHash, "catalog.json"), "catalog");
        Write(Path.Combine(CdnDirectory, "Android", CatalogHash, SharedBundle), "shared bundle");
        Write(Path.Combine(CdnDirectory, "Android", CatalogHash, "en", EnglishBundle), "english bundle");
        Write(Path.Combine(CdnDirectory, "Android", RenamedBundleHash, RenamedBundle), "renamed bundle");
        Write(Path.Combine(CdnDirectory, "notices.txt"), "notices");
        Write(Path.Combine(ApkPackDirectory, CatalogHash, AssetPackBundle), "asset pack bundle");
        Write(Path.Combine(ApkPackDirectory, "notices-in-pack.txt"), "pack only");
        Write(Path.Combine(_root, OutsideFile), "outside");
    }

    public string CdnDirectory => Path.Combine(_root, "cdn");

    public string ApkPackDirectory => Path.Combine(_root, "assetpack");

    protected override Dictionary<string, object>? CommandLineArguments()
    {
        var arguments = base.CommandLineArguments() ?? [];
        arguments["Cdn:Directory"] = CdnDirectory;
        arguments["Cdn:ApkPackDirectory"] = ApkPackDirectory;

        return arguments;
    }

    public new void Dispose()
    {
        base.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
