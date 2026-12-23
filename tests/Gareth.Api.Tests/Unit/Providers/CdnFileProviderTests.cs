using Gareth.Infrastructure.Providers.Cdn;

namespace Gareth.Api.Tests.Unit.Providers;

public sealed class CdnFileProviderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("gareth-cdn-files-").FullName;
    private readonly CdnFileProvider _cdnFileProvider = new();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact(DisplayName = "Cdn file provider should find a file that exists")]
    public void Test1()
    {
        Given("a file on disk");
        var path = Path.Combine(_root, "bundle");
        File.WriteAllBytes(path, new byte[3]);

        When("I ask whether it exists");
        var exists = _cdnFileProvider.FileExists(path);

        Then("I expect it to exist");
        exists.Should().BeTrue();
    }

    [Theory(DisplayName = "Cdn file provider should not find a file when the path is ")]
    [InlineData("a missing file", "missing")]
    [InlineData("a directory", "")]
    public void Test2(string _, string name)
    {
        When("I ask whether it exists");
        var exists = _cdnFileProvider.FileExists(Path.Combine(_root, name));

        Then("I expect it not to exist");
        exists.Should().BeFalse();
    }

    [Fact(DisplayName = "Cdn file provider should give a file's size in bytes")]
    public void Test3()
    {
        Given("a file of 1500 bytes");
        var path = Path.Combine(_root, "bundle");
        File.WriteAllBytes(path, new byte[1500]);

        When("I ask for its size");
        var size = _cdnFileProvider.SizeOf(path);

        Then("I expect 1500");
        size.Should().Be(1500);
    }
}
