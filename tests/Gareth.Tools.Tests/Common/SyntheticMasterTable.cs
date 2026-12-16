using System.Security.Cryptography;
using System.Text;

namespace Gareth.Tools.Tests.Common;

public static class SyntheticMasterTable
{
    public static byte[] Create(int slotCount, params IReadOnlyDictionary<int, object>[] rows)
    {
        var table = new MemoryStream();
        Number(table, 12);
        table.Write([6, 0, 8, 0, 4, 0, 0, 0]);
        Number(table, 8);
        Number(table, 4);
        Number(table, rows.Length);
        var rowOffsets = table.Position;
        table.Write(new byte[rows.Length * 4]);

        for (var index = 0; index < rows.Length; index++)
        {
            var row = WriteRow(table, slotCount, rows[index]);
            PatchOffset(table, rowOffsets + (index * 4), row);
        }

        return table.ToArray();
    }

    public static byte[] Encrypt(byte[] plain, byte[] password)
    {
        var salt = Enumerable.Range(1, 16).Select(value => (byte)value).ToArray();
        var derived = Rfc2898DeriveBytes.Pbkdf2(SHA256.HashData(password), salt, 10, HashAlgorithmName.SHA1, 48);
        using var aes = Aes.Create();
        aes.Key = derived[..32];
        byte[] contents = [.. new byte[16], .. plain];
        var cipherText = aes.EncryptCbc(contents, derived[32..]);
        return [.. cipherText[..16], .. salt, .. cipherText[16..]];
    }

    private static long WriteRow(MemoryStream table, int slotCount, IReadOnlyDictionary<int, object> row)
    {
        var slots = table.Position;
        table.Write(BitConverter.GetBytes((ushort)(4 + (slotCount * 2))));
        table.Write(BitConverter.GetBytes((ushort)(4 + (slotCount * 8))));
        for (var slot = 0; slot < slotCount; slot++)
        {
            table.Write(BitConverter.GetBytes((ushort)(row.ContainsKey(slot) ? 4 + (slot * 8) : 0)));
        }

        var start = table.Position;
        Number(table, (int)(start - slots));
        table.Write(new byte[slotCount * 8]);
        foreach (var (slot, value) in row)
        {
            WriteField(table, start + 4 + (slot * 8), value);
        }

        return start;
    }

    private static void WriteField(MemoryStream table, long field, object value)
    {
        if (value is string text)
        {
            PatchOffset(table, field, table.Length);
            var bytes = Encoding.UTF8.GetBytes(text);
            Number(table, bytes.Length);
            table.Write(bytes);
            return;
        }

        table.Position = field;
        table.Write(value switch
        {
            int number => BitConverter.GetBytes(number),
            long number => BitConverter.GetBytes(number),
            float number => BitConverter.GetBytes(number),
            _ => BitConverter.GetBytes((bool)value),
        });
        table.Position = table.Length;
    }

    private static void PatchOffset(MemoryStream table, long position, long target)
    {
        table.Position = position;
        Number(table, (int)(target - position));
        table.Position = table.Length;
    }

    private static void Number(MemoryStream table, int value) => table.Write(BitConverter.GetBytes(value));
}
