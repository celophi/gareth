using System.IO.Compression;

namespace Gareth.Api.Protocol;

public static class GameBodyCodec
{
    private const uint Seed = 0x15CD;
    private const uint Multiplier = 0x015A4E35;

    public static byte[] Pack(byte[] json)
    {
        using var compressed = new MemoryStream();

        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(json);
        }

        return Encode(compressed.ToArray());
    }

    public static byte[] Unpack(byte[] wire)
    {
        using var gzip = new GZipStream(new MemoryStream(Decode(wire)), CompressionMode.Decompress);
        using var json = new MemoryStream();
        gzip.CopyTo(json);

        return json.ToArray();
    }

    public static byte[] Encode(ReadOnlySpan<byte> plain)
    {
        var wire = new byte[plain.Length];
        var state = Seed;
        byte previous = 0;

        for (var i = 0; i < plain.Length; i++)
        {
            wire[i] = (byte)(plain[i] ^ ((state ^ previous) & 0xFF));
            previous = wire[i];
            state = unchecked((state * Multiplier) + 1);
        }

        return wire;
    }

    public static byte[] Decode(ReadOnlySpan<byte> wire)
    {
        var plain = new byte[wire.Length];
        var state = Seed;
        byte previous = 0;

        for (var i = 0; i < wire.Length; i++)
        {
            plain[i] = (byte)(wire[i] ^ ((state ^ previous) & 0xFF));
            previous = wire[i];
            state = unchecked((state * Multiplier) + 1);
        }

        return plain;
    }
}
