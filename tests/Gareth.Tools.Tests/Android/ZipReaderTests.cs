using System.Buffers.Binary;
using System.Text;
using Gareth.Tools.Android;

namespace Gareth.Tools.Tests.Android;

public class ZipReaderTests
{
    [Fact(DisplayName = "Zip reader should read a stored entry's data as it is")]
    public void Test1()
    {
        Given("an archive with a stored entry");
        var zip = TestZip.Create(("resources.arsc", "stored data", true));

        When("I read the entry");
        var reader = new ZipReader(new MemoryStream(zip));
        var data = reader.Read(reader.Entry("resources.arsc"));

        Then("I expect its data");
        Encoding.UTF8.GetString(data).Should().Be("stored data");
    }

    [Theory(DisplayName = "Zip reader should refuse the archive when ")]
    [InlineData("it is not a zip archive", "The file is not a zip archive: it has no end of central directory record.")]
    [InlineData("it is a ZIP64 archive", "ZIP64 archives are not supported.")]
    [InlineData("its central directory is damaged", "The central directory is damaged at byte 0.")]
    public void Test2(string problem, string expectedMessage)
    {
        Given("an archive with the problem");
        var zip = TestZip.Create(("classes.dex", "code", false));
        var eocd = zip.Length - 22;
        var centralDirectory = (int)BinaryPrimitives.ReadUInt32LittleEndian(zip.AsSpan(eocd + 16));
        switch (problem)
        {
            case "it is not a zip archive":
                zip = Encoding.UTF8.GetBytes(new string('x', 100));
                break;
            case "it is a ZIP64 archive":
                BinaryPrimitives.WriteUInt32LittleEndian(zip.AsSpan(eocd + 16), uint.MaxValue);
                break;
            default:
                zip[centralDirectory] ^= 0xff;
                break;
        }

        When("I open it");
        var open = () => new ZipReader(new MemoryStream(zip));

        Then("I expect an error that says why");
        open.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }

    [Theory(DisplayName = "Zip reader should refuse to read an entry when ")]
    [InlineData("its data does not match its CRC", "resources.arsc fails its CRC check.")]
    [InlineData("it uses an unsupported compression method", "resources.arsc uses compression method 12, which is not supported.")]
    [InlineData("its local header is missing", "The local header of resources.arsc is missing.")]
    [InlineData("it is not in the archive", "The archive has no entry missing.bin.")]
    public void Test3(string problem, string expectedMessage)
    {
        Given("an archive whose stored entry has the problem");
        var zip = TestZip.Create(("resources.arsc", "stored data", true));
        var centralDirectory = (int)BinaryPrimitives.ReadUInt32LittleEndian(zip.AsSpan(zip.Length - 22 + 16));
        var name = "resources.arsc";
        switch (problem)
        {
            case "its data does not match its CRC":
                zip[30 + name.Length] ^= 0xff;
                break;
            case "it uses an unsupported compression method":
                BinaryPrimitives.WriteUInt16LittleEndian(zip.AsSpan(centralDirectory + 10), 12);
                break;
            case "its local header is missing":
                zip[0] ^= 0xff;
                break;
            default:
                name = "missing.bin";
                break;
        }

        When("I read it");
        var reader = new ZipReader(new MemoryStream(zip));
        var read = () => reader.Read(reader.Entry(name));

        Then("I expect an error that says why");
        read.Should().Throw<InvalidDataException>().WithMessage(expectedMessage);
    }
}
