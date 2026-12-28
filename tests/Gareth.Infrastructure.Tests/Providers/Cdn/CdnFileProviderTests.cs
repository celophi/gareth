using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Cdn;

namespace Gareth.Infrastructure.Tests.Providers.Cdn;

public sealed class CdnFileProviderTests : IDisposable
{
    private const string Hash = "0123456789abcdef0123456789abcdef";
    private const string Bundle = "11111111111111111111111111111111.bundle";

    private readonly string _root = Directory.CreateTempSubdirectory("gareth-cdn-files-").FullName;
    private readonly CdnFileProvider _cdnFileProvider;

    public CdnFileProviderTests() => _cdnFileProvider = new CdnFileProvider(Path.Combine(_root, "cdn"), Path.Combine(_root, "packs"));

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory(DisplayName = "Cdn file provider should find a file with its size when it is in ")]
    [InlineData("the CDN folder", $"cdn/Android/{Hash}/{Bundle}", $"Android/{Hash}/{Bundle}")]
    [InlineData("a language folder", $"cdn/Android/{Hash}/en/{Bundle}", $"Android/{Hash}/en/{Bundle}")]
    [InlineData("the shared folder, asked for by language", $"cdn/Android/{Hash}/{Bundle}", $"Android/{Hash}/zh-Hans/{Bundle}")]
    [InlineData("the asset packs", $"packs/{Hash}/{Bundle}", $"Android/{Hash}/{Bundle}")]
    [InlineData("the asset packs, asked for by language", $"packs/{Hash}/{Bundle}", $"Android/{Hash}/en/{Bundle}")]
    public void Test1(string _, string storedAt, string relativePath)
    {
        Given("a file of 1500 bytes there");
        var path = Write(storedAt, 1500);

        When("I look for it");
        var file = _cdnFileProvider.Find(relativePath);

        Then("I expect its path and size");
        file.Should().Be(new CdnFile(path, 1500));
    }

    [Theory(DisplayName = "Cdn file provider should find nothing when the path is ")]
    [InlineData("a missing file", $"Android/{Hash}/missing.bundle")]
    [InlineData("a folder", $"Android/{Hash}")]
    [InlineData("outside the CDN folder", "../secret.txt")]
    [InlineData("outside the asset packs", "Android/../../secret.txt")]
    public void Test2(string _, string relativePath)
    {
        Given("a bundle, and a file next to the folders");
        Write($"cdn/Android/{Hash}/{Bundle}", 1);
        Write("secret.txt", 1);

        When("I look for that path");
        var file = _cdnFileProvider.Find(relativePath);

        Then("I expect nothing");
        file.Should().BeNull();
    }

    [Fact(DisplayName = "Cdn file provider should prefer a language's own bundle to the shared one")]
    public void Test3()
    {
        Given("the same bundle in a language folder and in the shared folder");
        var own = Write($"cdn/Android/{Hash}/en/{Bundle}", 2);
        Write($"cdn/Android/{Hash}/{Bundle}", 1);

        When("I look for it by language");
        var file = _cdnFileProvider.Find($"Android/{Hash}/en/{Bundle}");

        Then("I expect the language's own");
        file.Should().Be(new CdnFile(own, 2));
    }

    private string Write(string relativePath, int size)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[size]);

        return path;
    }
}
