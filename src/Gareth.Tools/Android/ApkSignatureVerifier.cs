using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Gareth.Tools.Android;

public static class ApkSignatureVerifier
{
    private const int FooterLength = 24;

    public static X509Certificate2 Verify(Stream apk)
    {
        var layout = ZipLayout.Read(apk);
        var centralDirectoryOffset = layout.CentralDirectoryOffset;

        var footer = new byte[FooterLength];
        if (centralDirectoryOffset >= FooterLength)
        {
            apk.Seek(centralDirectoryOffset - FooterLength, SeekOrigin.Begin);
            apk.ReadExactly(footer);
        }

        if (!footer.AsSpan(8).SequenceEqual(ApkSignatureSchemeV2.Magic))
        {
            throw new CryptographicException("The APK has no APK Signing Block.");
        }

        var blockSize = BinaryPrimitives.ReadInt64LittleEndian(footer);
        var blockStart = centralDirectoryOffset - blockSize - 8;
        if (blockSize < FooterLength || blockStart < 0)
        {
            throw new CryptographicException("The APK Signing Block's size is not valid.");
        }

        var block = new byte[blockSize + 8];
        apk.Seek(blockStart, SeekOrigin.Begin);
        apk.ReadExactly(block);
        if (BinaryPrimitives.ReadInt64LittleEndian(block) != blockSize)
        {
            throw new CryptographicException("The APK Signing Block's two sizes differ.");
        }

        var signer = Items(new LengthPrefixedReader(FindPair(block.AsSpan(8, block.Length - 8 - FooterLength))).Next()).First();
        var reader = new LengthPrefixedReader(signer);
        var signedData = reader.Next();
        var signatures = Items(reader.Next());
        var publicKey = reader.Next();

        var signature = signatures
            .Select(entry => (Algorithm: BinaryPrimitives.ReadUInt32LittleEndian(entry), Value: new LengthPrefixedReader(entry[4..]).Next()))
            .FirstOrDefault(entry => entry.Algorithm == ApkSignatureSchemeV2.RsaPkcs1Sha256);
        if (signature.Value is null)
        {
            throw new CryptographicException("The APK has no RSA PKCS#1 SHA-256 signature.");
        }

        using (var rsa = RSA.Create())
        {
            rsa.ImportSubjectPublicKeyInfo(publicKey, out _);
            if (!rsa.VerifyData(signedData, signature.Value, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            {
                throw new CryptographicException("The APK's signature does not match its signed data.");
            }
        }

        var signedDataReader = new LengthPrefixedReader(signedData);
        var digest = Items(signedDataReader.Next())
            .Select(entry => (Algorithm: BinaryPrimitives.ReadUInt32LittleEndian(entry), Value: new LengthPrefixedReader(entry[4..]).Next()))
            .First(entry => entry.Algorithm == ApkSignatureSchemeV2.RsaPkcs1Sha256).Value;
        var certificate = X509CertificateLoader.LoadCertificate(Items(signedDataReader.Next()).First());

        if (!certificate.PublicKey.ExportSubjectPublicKeyInfo().AsSpan().SequenceEqual(publicKey))
        {
            certificate.Dispose();
            throw new CryptographicException("The APK's certificate does not hold the key it was signed with.");
        }

        var centralDirectory = new byte[layout.CentralDirectorySize];
        apk.Seek(centralDirectoryOffset, SeekOrigin.Begin);
        apk.ReadExactly(centralDirectory);
        var endOfCentralDirectory = new byte[ZipLayout.EndOfCentralDirectoryLength];
        apk.Seek(layout.EndOfCentralDirectoryOffset, SeekOrigin.Begin);
        apk.ReadExactly(endOfCentralDirectory);

        var actual = ApkContentDigest.Compute(apk, blockStart, centralDirectory, endOfCentralDirectory, blockStart);
        if (!actual.AsSpan().SequenceEqual(digest))
        {
            certificate.Dispose();
            throw new CryptographicException("The APK's contents do not match its signed digest.");
        }

        return certificate;
    }

    private static byte[] FindPair(ReadOnlySpan<byte> pairs)
    {
        while (pairs.Length >= 12)
        {
            var length = BinaryPrimitives.ReadInt64LittleEndian(pairs);
            if (length < 4 || length > pairs.Length - 8)
            {
                break;
            }

            if (BinaryPrimitives.ReadUInt32LittleEndian(pairs[8..]) == ApkSignatureSchemeV2.BlockId)
            {
                return pairs.Slice(12, (int)length - 4).ToArray();
            }

            pairs = pairs[(int)(8 + length)..];
        }

        throw new CryptographicException("The APK Signing Block has no v2 signature.");
    }

    private static List<byte[]> Items(byte[] sequence)
    {
        var reader = new LengthPrefixedReader(sequence);
        var items = new List<byte[]>();
        while (reader.HasMore)
        {
            items.Add(reader.Next());
        }

        return items;
    }
}
