using System.Buffers.Binary;
using System.Text;
using Gareth.Tools.Patching;

namespace Gareth.Tools.Tests.Patching;

public class MetadataLiteralsTests
{
    [Fact(DisplayName = "Metadata literals should replace a literal in the string literal data when it is there once")]
    public void Test1()
    {
        Given("metadata with the literal once");
        var metadata = Metadata("before\0https://old.example/\0after");

        When("I patch it");
        MetadataLiterals.Apply(metadata, [new LiteralPatch("api", "https://old.example/", "http://new.example//", "API.")]);

        Then("I expect the new literal, and its neighbours unchanged");
        Encoding.UTF8.GetString(metadata, 64, metadata.Length - 64).Should().Be("before\0http://new.example//\0after");
    }

    [Theory(DisplayName = "Metadata literals should refuse to patch when the literal ")]
    [InlineData("is missing", "before\0after", "api: the client does not contain 'https://old.example/'. Is this the supported APK?")]
    [InlineData("is there twice", "https://old.example/\0https://old.example/", "api: the client contains 'https://old.example/' more than once.")]
    public void Test2(string _, string literals, string expectedMessage)
    {
        Given("metadata without exactly one copy of the literal");
        var metadata = Metadata(literals);

        When("I patch it");
        var apply = () => MetadataLiterals.Apply(metadata, [new LiteralPatch("api", "https://old.example/", "http://new.example//", "API.")]);

        Then("I expect an error that says why");
        apply.Should().Throw<OperatorException>().WithMessage(expectedMessage);
    }

    [Fact(DisplayName = "Metadata literals should refuse a replacement when it is not the literal's length")]
    public void Test3()
    {
        Given("metadata with the literal");
        var metadata = Metadata("https://old.example/");

        When("I patch it with a shorter replacement");
        var apply = () => MetadataLiterals.Apply(metadata, [new LiteralPatch("api", "https://old.example/", "http://new/", "API.")]);

        Then("I expect an error");
        apply.Should().Throw<OperatorException>().WithMessage("api: the replacement must be as long as the original.");
    }

    [Theory(DisplayName = "Metadata literals should refuse data when it ")]
    [InlineData("is not IL2CPP metadata", 0x12345678u, 27, 64)]
    [InlineData("is another metadata version", 0xFAB11BAFu, 29, 64)]
    [InlineData("has a literal table outside the file", 0xFAB11BAFu, 27, 4096)]
    public void Test4(string _, uint magic, int version, int literalOffset)
    {
        Given("metadata with a bad header");
        var metadata = Metadata("https://old.example/");
        BinaryPrimitives.WriteUInt32LittleEndian(metadata, magic);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(4), version);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(16), literalOffset);

        When("I look for the literal table");
        var find = () => MetadataLiterals.StringLiteralData(metadata);

        Then("I expect an error");
        find.Should().Throw<OperatorException>();
    }

    private static byte[] Metadata(string literals)
    {
        var blob = Encoding.UTF8.GetBytes(literals);
        var metadata = new byte[64 + blob.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(metadata, 0xFAB11BAF);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(4), 27);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(16), 64);
        BinaryPrimitives.WriteInt32LittleEndian(metadata.AsSpan(20), blob.Length);
        blob.CopyTo(metadata, 64);
        return metadata;
    }
}
