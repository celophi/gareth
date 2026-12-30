using System.Buffers.Binary;
using Gareth.Testing;
using Gareth.Tools.Android;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Android;

public class AndroidBinaryXmlTests
{
    private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

    [Fact(DisplayName = "Android binary xml should write the same bytes it read when nothing changes")]
    public void Test1()
    {
        Given("a manifest compiled by aapt2");
        var original = Fixtures.Manifest();

        When("I parse it and write it again");
        var written = AndroidBinaryXml.Parse(original).ToBytes();

        Then("I expect identical bytes");
        written.Should().Equal(original);
    }

    [Fact(DisplayName = "Android binary xml should add the cleartext attribute in resource id order when the element does not have it")]
    public void Test2()
    {
        Given("a manifest whose application has no usesCleartextTraffic");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());
        var before = manifest.Elements();

        When("I set it to true");
        var patch = ClientPatches.Cleartext;
        manifest.SetBooleanAttribute(patch.Element, AndroidNamespace, patch.Attribute, patch.ResourceId, patch.Value);

        Then("I expect it between extractNativeLibs and resizeableActivity, as a true boolean");
        var after = AndroidBinaryXml.Parse(manifest.ToBytes()).Elements();
        after.Single(element => element.Name == "application").Attributes.Select(attribute => attribute.ToString()).Should().Equal(
            $"{AndroidNamespace}:label(0x01010001)=[03]Fixture",
            $"{AndroidNamespace}:allowBackup(0x01010280)=[12]0x00000000",
            $"{AndroidNamespace}:extractNativeLibs(0x010104ea)=[12]0xffffffff",
            $"{AndroidNamespace}:usesCleartextTraffic(0x010104ec)=[12]0xffffffff",
            $"{AndroidNamespace}:resizeableActivity(0x010104f6)=[12]0x00000000");

        Then("I expect every other element and attribute, including string values, to be unchanged");
        after.Where(element => element.Name != "application").Should().BeEquivalentTo(before.Where(element => element.Name != "application"),
            options => options.WithStrictOrdering());
    }

    [Fact(DisplayName = "Android binary xml should change the value in place when the element already has the attribute")]
    public void Test3()
    {
        Given("a manifest whose application has allowBackup false");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());
        var length = manifest.ToBytes().Length;

        When("I set allowBackup to true");
        manifest.SetBooleanAttribute("application", AndroidNamespace, "allowBackup", 0x01010280, true);

        Then("I expect the value to be true and the document to be the same size");
        manifest.Elements().Single(element => element.Name == "application").Attributes
            .Single(attribute => attribute.Name == "allowBackup").Value.Should().Be("0xffffffff");
        manifest.ToBytes().Should().HaveCount(length);
    }

    [Fact(DisplayName = "Android binary xml should refuse to set an attribute when the element is not in the manifest")]
    public void Test4()
    {
        Given("a manifest without a service element");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());

        When("I set an attribute on <service>");
        var set = () => manifest.SetBooleanAttribute("service", AndroidNamespace, "enabled", 0x0101000e, true);

        Then("I expect an error that names the element");
        set.Should().Throw<InvalidDataException>().WithMessage("The manifest has 0 <service> elements, expected 1.");
    }

    [Theory(DisplayName = "Android binary xml should refuse data that is not a binary manifest when it is ")]
    [InlineData("text", new byte[] { 0x3c, 0x3f, 0x78, 0x6d, 0x6c, 0x20, 0x76, 0x65 })]
    [InlineData("too short", new byte[] { 0x03, 0x00 })]
    public void Test5(string _, byte[] data)
    {
        When("I parse it");
        var parse = () => AndroidBinaryXml.Parse(data);

        Then("I expect an error");
        parse.Should().Throw<InvalidDataException>();
    }

    [Fact(DisplayName = "Android binary xml should produce a manifest that aapt2 reads with the attribute set")]
    public async Task Test6()
    {
        Given("aapt2, if this machine has it, and the fixture with the cleartext attribute added");
        var aapt2 = AndroidSdk.BuildTool("aapt2");
        Assert.SkipUnless(aapt2 is not null, "The Android SDK build tools are not installed.");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());
        var patch = ClientPatches.Cleartext;
        manifest.SetBooleanAttribute(patch.Element, AndroidNamespace, patch.Attribute, patch.ResourceId, patch.Value);
        using var directory = new TemporaryDirectory();
        manifest.AddPackageQuery("com.android.vending");
        manifest.AddPackageQuery("com.google.android.gms");
        var apk = Path.Combine(directory.Path, "manifest.apk");
        await File.WriteAllBytesAsync(apk, TestZip.Create(("AndroidManifest.xml", "placeholder", false)), TestContext.Current.CancellationToken);
        using (var archive = System.IO.Compression.ZipFile.Open(apk, System.IO.Compression.ZipArchiveMode.Update))
        {
            archive.GetEntry("AndroidManifest.xml")!.Delete();
            await using var stream = archive.CreateEntry("AndroidManifest.xml").Open();
            await stream.WriteAsync(manifest.ToBytes(), TestContext.Current.CancellationToken);
        }

        When("aapt2 dumps it");
        var (exitCode, output) = await AndroidSdk.RunAsync(aapt2!, "dump", "xmltree", "--file", "AndroidManifest.xml", apk);

        Then("I expect the attribute, and the activity after it intact");
        exitCode.Should().Be(0, output);
        output.Should().Contain($"A: {AndroidNamespace}:usesCleartextTraffic(0x010104ec)=true")
            .And.Contain($"A: {AndroidNamespace}:name(0x01010003)=\".Main\"")
            .And.Contain("E: queries")
            .And.Contain($"A: {AndroidNamespace}:name(0x01010003)=\"com.android.vending\"")
            .And.Contain($"A: {AndroidNamespace}:name(0x01010003)=\"com.google.android.gms\"");
    }

    [Trait(GameData.Trait, GameData.Value)]
    [Fact(DisplayName = "Android binary xml should write the real client's manifest back byte for byte when the original APK is in data/originals")]
    public void Test7()
    {
        Given("the real client's manifest, if this machine has the original APK");
        var originals = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "originals"));
        var apk = Directory.Exists(originals) ? Directory.GetFiles(originals, "*.apk").FirstOrDefault() : null;
        GameData.Require(apk is not null, $"There is no APK in {originals}.");
        using var stream = File.OpenRead(apk!);
        var reader = new ZipReader(stream);
        var original = reader.Read(reader.Entry(ClientPatches.ManifestEntry));

        When("I parse it and write it again");
        var written = AndroidBinaryXml.Parse(original).ToBytes();

        Then("I expect identical bytes");
        written.Should().Equal(original);
    }

    [Theory(DisplayName = "Android binary xml should refuse a manifest when ")]
    [InlineData("its string pool is UTF-8", "The manifest's string pool is UTF-8 or styled, which is not supported.")]
    [InlineData("it has an unknown chunk", "The manifest has a chunk of type 0x0200, which is not supported.")]
    [InlineData("a chunk runs past its end", "The manifest has a damaged chunk at byte 8.")]
    public void Test8(string problem, string expectedMessage)
    {
        Given("the fixture with the problem");
        var manifest = Fixtures.Manifest();
        var stringPoolSize = (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(manifest.AsSpan(12));
        switch (problem)
        {
            case "its string pool is UTF-8":
                manifest[8 + 16 + 1] = 0x01;
                break;
            case "it has an unknown chunk":
                var resourceMapSize = (int)System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(manifest.AsSpan(8 + stringPoolSize + 4));
                System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(manifest.AsSpan(8 + stringPoolSize + resourceMapSize), 0x0200);
                break;
            default:
                System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(manifest.AsSpan(12), (uint)manifest.Length);
                break;
        }

        When("I parse it");
        var parse = () => AndroidBinaryXml.Parse(manifest);

        Then("I expect an error that says why");
        parse.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Fact(DisplayName = "Android binary xml should preserve existing elements when adding a package query")]
    public void Test9()
    {
        Given("a manifest with no package queries");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());
        var before = manifest.Elements();

        When("I add visibility for the Play Store");
        manifest.AddPackageQuery("com.android.vending");

        Then("I expect the original elements followed by a queries element and the named package");
        var after = AndroidBinaryXml.Parse(manifest.ToBytes()).Elements();
        after.Take(before.Count).Should().BeEquivalentTo(before, options => options.WithStrictOrdering());
        after.Skip(before.Count).Select(element => element.Path).Should().Equal("manifest/queries", "manifest/queries/package");
        after[^1].Attributes.Should().ContainSingle().Which.Should().Be(
            new BinaryXmlAttributeEntry(AndroidNamespace, "name", 0x01010003, AndroidBinaryXml.TypeString, "com.android.vending"));
    }

    [Fact(DisplayName = "Android binary xml should leave an existing package query unchanged")]
    public void Test10()
    {
        Given("a manifest that already declares the Play Store");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());
        manifest.AddPackageQuery("com.android.vending");
        var before = manifest.ToBytes();

        When("I add the same package query again");
        manifest.AddPackageQuery("com.android.vending");

        Then("I expect identical bytes");
        manifest.ToBytes().Should().Equal(before);
    }

    [Fact(DisplayName = "Android binary xml should append packages inside the existing queries element")]
    public void Test11()
    {
        Given("a manifest with a package query");
        var manifest = AndroidBinaryXml.Parse(Fixtures.Manifest());
        manifest.AddPackageQuery("com.android.vending");

        When("I add visibility for Play Services");
        manifest.AddPackageQuery("com.google.android.gms");

        Then("I expect one queries element with both packages");
        var elements = AndroidBinaryXml.Parse(manifest.ToBytes()).Elements();
        elements.Count(element => element.Name == "queries").Should().Be(1);
        elements.Where(element => element.Name == "package").SelectMany(element => element.Attributes)
            .Select(attribute => attribute.Value).Should().Equal("com.android.vending", "com.google.android.gms");
    }

    [Theory(DisplayName = "Android binary xml should refuse to list the elements when ")]
    [InlineData("an element is closed under another's name", true, "The manifest closes <application>, which is not the element that is open.")]
    [InlineData("an element is never closed", false, "The manifest never closes <manifest>.")]
    public void Test12(string _, bool isClosedAsAnother, string expectedMessage)
    {
        Given("a manifest whose last closing element is wrong or missing");
        var damaged = WithLastElementClosed(Fixtures.Manifest(), isClosedAsAnother);

        When("I list its elements");
        var list = () => AndroidBinaryXml.Parse(damaged).Elements();

        Then("I expect an error that names the element");
        list.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    private static byte[] WithLastElementClosed(byte[] manifest, bool asAnother)
    {
        const ushort endElementType = 0x0103;
        const int nameOffset = 20;
        var ends = new List<(int Offset, int Size)>();
        for (int offset = 8, size; offset < manifest.Length; offset += size)
        {
            size = (int)BinaryPrimitives.ReadUInt32LittleEndian(manifest.AsSpan(offset + 4));
            if (BinaryPrimitives.ReadUInt16LittleEndian(manifest.AsSpan(offset)) == endElementType)
            {
                ends.Add((offset, size));
            }
        }

        var last = ends[^1];
        if (asAnother)
        {
            manifest.AsSpan(ends[^2].Offset + nameOffset, 4).CopyTo(manifest.AsSpan(last.Offset + nameOffset));
            return manifest;
        }

        byte[] shorter = [.. manifest[..last.Offset], .. manifest[(last.Offset + last.Size)..]];
        BinaryPrimitives.WriteUInt32LittleEndian(shorter.AsSpan(4), (uint)shorter.Length);
        return shorter;
    }
}
