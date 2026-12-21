using Gareth.Testing;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Originals;

public class KnownApksTests
{
    [Fact(DisplayName = "Known APKs should each have patches and a server data source, since the tools need both")]
    public void Test1()
    {
        When("I list the versions of the known APKs");
        var versions = KnownApks.All.Select(known => known.Version).ToList();

        Then("I expect one APK for each version the tools can patch and prepare");
        versions.Should().BeEquivalentTo(ClientPatches.ByVersion.Keys).And.BeEquivalentTo(ServerDataSources.ByVersion.Keys);
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Known APKs should match the real APK when it is in data/originals")]
    public async Task Test2()
    {
        Given("the real originals, if this machine has them");
        var directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        GameData.Require(Directory.Exists(directory), $"The originals are not in {directory}.");

        When("I look for a supported APK");
        var apk = await new ApkFinder(new FileSystemProvider(), KnownApks.All)
            .FindAsync(null, directory, TestContext.Current.CancellationToken);

        Then("I expect the supported version");
        apk.Target.Should().Be(KnownApks.All.Single());
        apk.IsSupported.Should().BeTrue();
    }
}
