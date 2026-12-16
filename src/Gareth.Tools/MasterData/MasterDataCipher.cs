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
}
