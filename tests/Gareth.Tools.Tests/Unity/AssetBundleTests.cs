using System.Text;
using Gareth.Tools.Unity;

namespace Gareth.Tools.Tests.Unity;

public class AssetBundleTests
{
    private static readonly Dictionary<string, byte[]> Assets = new()
    {
        ["Assets/First.bytes"] = Encoding.UTF8.GetBytes("first asset"),
        ["Assets/Second.bytes"] = [0x00, 0xff, 0x80],
    };

    [Theory(DisplayName = "Asset bundle should give each text asset's exact bytes when the bundle ")]
    [InlineData("is compressed with LZ4", SyntheticBundle.Lz4, true)]
    [InlineData("is not compressed", SyntheticBundle.Uncompressed, true)]
    [InlineData("keeps its block list at the end", SyntheticBundle.UncompressedInfoAtEnd, true)]
    [InlineData("has no type trees", SyntheticBundle.Lz4, false)]
    public void Test1(string _, int flags, bool typeTree)
    {
        Given("a bundle with two text assets");
        var bundle = SyntheticBundle.Create(Assets, flags, typeTree);

        When("I read it");
        var read = AssetBundle.Read(bundle);

        Then("I expect the bytes of each asset");
        read.ReadTextAsset("Assets/First.bytes").Should().Equal(Assets["Assets/First.bytes"]);
        read.ReadTextAsset("Assets/Second.bytes").Should().Equal(Assets["Assets/Second.bytes"]);
    }

    [Fact(DisplayName = "Asset bundle should name the missing asset when it has no such text asset")]
    public void Test2()
    {
        Given("a bundle without the asset");
        var bundle = AssetBundle.Read(SyntheticBundle.Create(Assets));

        When("I read the asset");
        var act = () => bundle.ReadTextAsset("Assets/Third.bytes");

        Then("I expect an error that names it");
        act.Should().Throw<InvalidDataException>().WithMessage("The bundle has no text asset Assets/Third.bytes.");
    }

    [Fact(DisplayName = "Asset bundle should be refused when the file is not a Unity bundle")]
    public void Test3()
    {
        Given("a file with another signature");
        var file = SyntheticBundle.Wrap(SyntheticBundle.SerializedFile(Assets), SyntheticBundle.Lz4, "UnityWeb");

        When("I read it");
        var act = () => AssetBundle.Read(file);

        Then("I expect it to be refused");
        act.Should().Throw<InvalidDataException>().WithMessage("The file is not a UnityFS bundle of version 7.");
    }

    [Fact(DisplayName = "Asset bundle should be refused when it uses a compression type that is not supported")]
    public void Test4()
    {
        Given("a bundle marked as LZMA");
        var bundle = SyntheticBundle.Create(Assets, flags: 0x41);

        When("I read it");
        var act = () => AssetBundle.Read(bundle);

        Then("I expect an error that gives the type");
        act.Should().Throw<InvalidDataException>().WithMessage("The bundle uses compression type 1, which is not supported.");
    }

    [Fact(DisplayName = "Asset bundle should be refused when its contents have another format version")]
    public void Test5()
    {
        Given("a bundle whose file has format version 21");
        var file = SyntheticBundle.SerializedFile(Assets);
        file[11] = 21;

        When("I read it");
        var act = () => AssetBundle.Read(SyntheticBundle.Wrap(file, SyntheticBundle.Lz4));

        Then("I expect an error that gives the version");
        act.Should().Throw<InvalidDataException>().WithMessage("The Unity file has format version 21; only 22 is supported.");
    }

    [Fact(DisplayName = "Asset bundle should be refused when it is cut short")]
    public void Test6()
    {
        Given("a bundle without its last 20 bytes");
        var bundle = SyntheticBundle.Create(Assets, SyntheticBundle.Uncompressed)[..^20];

        When("I read it");
        var act = () => AssetBundle.Read(bundle);

        Then("I expect it to be refused");
        act.Should().Throw<InvalidDataException>().WithMessage("The Unity file refers to byte *");
    }
}
