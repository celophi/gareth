using Gareth.Tools.Originals;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Originals;

public class KnownOriginalsTests
{
    [Fact(DisplayName = "Known originals should list an APK and a device data backup for every supported version")]
    public void Test1()
    {
        When("I group the known originals by version");
        var versions = KnownOriginals.All.GroupBy(original => original.Version).ToList();

        Then("I expect each version to have exactly one APK and one device data backup");
        versions.Should().NotBeEmpty();
        versions.Should().AllSatisfy(version => version.Select(original => original.Kind)
            .Should().BeEquivalentTo([OriginalKind.Apk, OriginalKind.DeviceData]));
    }

    [Fact(DisplayName = "Known originals should match the real originals when they are in data/originals")]
    public async Task Test2()
    {
        Given("the real originals, if this machine has them");
        var directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        Assert.SkipUnless(Directory.Exists(directory), $"The originals are not in {directory}.");

        When("I check the folder");
        var check = await new OriginalsVerifier(new FileSystemProvider(), KnownOriginals.All)
            .CheckAsync(directory, TestContext.Current.CancellationToken);

        Then("I expect every supported version to be complete");
        check.CompleteVersions.Should().BeEquivalentTo(KnownOriginals.All.Select(original => original.Version).Distinct());
    }
}
