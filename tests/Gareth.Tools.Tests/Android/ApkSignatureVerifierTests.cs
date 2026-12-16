using System.Buffers.Binary;
using System.Security.Cryptography;
using Gareth.Tools.Android;

namespace Gareth.Tools.Tests.Android;

public sealed class ApkSignatureVerifierTests : IDisposable
{
    private readonly ApkSigningKey _key = ApkSigningKey.Create(new FixedTimeProvider(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero))).Key;

    [Theory(DisplayName = "Apk signature verifier should refuse an APK when ")]
    [InlineData("it is not signed", "The APK has no APK Signing Block.")]
    [InlineData("its signing block's sizes differ", "The APK Signing Block's two sizes differ.")]
    [InlineData("its signing block has no v2 signature", "The APK Signing Block has no v2 signature.")]
    [InlineData("its signing block's size is impossible", "The APK Signing Block's size is not valid.")]
    public void Test1(string problem, string expectedMessage)
    {
        Given("an APK with the problem");
        var apk = problem == "it is not signed" ? TestZip.Create(("classes.dex", new string('c', 100), true)) : Signed();
        var footer = apk.AsSpan().LastIndexOf("APK Sig Block 42"u8);
        var blockSize = footer < 0 ? 0 : BinaryPrimitives.ReadInt64LittleEndian(apk.AsSpan(footer - 8));
        var blockStart = (int)(footer + 16 - blockSize - 8);
        if (problem == "its signing block's sizes differ")
        {
            BinaryPrimitives.WriteInt64LittleEndian(apk.AsSpan(blockStart), blockSize + 1);
        }
        else if (problem == "its signing block's size is impossible")
        {
            BinaryPrimitives.WriteInt64LittleEndian(apk.AsSpan(footer - 8), long.MaxValue / 2);
        }
        else if (problem == "its signing block has no v2 signature")
        {
            BinaryPrimitives.WriteUInt32LittleEndian(apk.AsSpan(blockStart + 16), 0x12345678);
        }

        When("I verify it");
        var verify = () => ApkSignatureVerifier.Verify(new MemoryStream(apk));

        Then("I expect an error that says why");
        verify.Should().Throw<CryptographicException>().WithMessage(expectedMessage);
    }

    public void Dispose() => _key.Dispose();

    private byte[] Signed()
    {
        using var output = new MemoryStream();
        ApkRebuilder.Rebuild(new ZipReader(new MemoryStream(TestZip.Create(("classes.dex", "code", false)))), new Dictionary<string, byte[]>(), new HashSet<string>(), output, _key);
        return output.ToArray();
    }
}
