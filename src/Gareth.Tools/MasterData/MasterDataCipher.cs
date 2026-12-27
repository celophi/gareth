using System.Security.Cryptography;

namespace Gareth.Tools.MasterData;

public static class MasterDataCipher
{
    private const int BlockLength = 16;
    private const int KeyLength = 32;
    private const int Iterations = 10;

    public static byte[] Decrypt(ReadOnlySpan<byte> encrypted, ReadOnlySpan<byte> password)
    {
        if (encrypted.Length < BlockLength * 3)
        {
            throw new InvalidDataException("The encrypted data is too short.");
        }

        var salt = encrypted.Slice(BlockLength, BlockLength);
        byte[] cipherText = [.. encrypted[..BlockLength], .. encrypted[(BlockLength * 2)..]];

        using var aes = Aes.Create();
        var derived = Rfc2898DeriveBytes.Pbkdf2(SHA256.HashData(password), salt, Iterations, HashAlgorithmName.SHA1, KeyLength + BlockLength);
        aes.Key = derived[..KeyLength];
        return aes.DecryptCbc(cipherText, derived.AsSpan(KeyLength))[BlockLength..];
    }

    public static byte[] ReEncrypt(ReadOnlySpan<byte> original, ReadOnlySpan<byte> password, ReadOnlySpan<byte> replacement)
    {
        var plain = Decrypt(original, password);
        if (replacement.Length != plain.Length)
        {
            throw new InvalidDataException("The replacement master table has a different length.");
        }

        var salt = original.Slice(BlockLength, BlockLength);
        var derived = Rfc2898DeriveBytes.Pbkdf2(SHA256.HashData(password), salt, Iterations, HashAlgorithmName.SHA1, KeyLength + BlockLength);
        using var aes = Aes.Create();
        aes.Key = derived[..KeyLength];
        byte[] cipherText = [.. original[..BlockLength], .. original[(BlockLength * 2)..]];
        var prefix = aes.DecryptCbc(cipherText, derived.AsSpan(KeyLength))[..BlockLength];
        byte[] contents = [.. prefix, .. replacement];
        var encrypted = aes.EncryptCbc(contents, derived.AsSpan(KeyLength));
        return [.. encrypted[..BlockLength], .. salt, .. encrypted[BlockLength..]];
    }
}
