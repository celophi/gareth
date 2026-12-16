namespace Gareth.Tools.Unity;

public static class Lz4Block
{
    private const int MinimumMatchLength = 4;
    private const int ExtendedLength = 15;

    public static byte[] Decompress(ReadOnlySpan<byte> source, int decompressedLength)
    {
        var output = new byte[decompressedLength];
        try
        {
            if (DecompressInto(source, output) != decompressedLength)
            {
                throw new InvalidDataException("The LZ4 block is shorter than its header says.");
            }
        }
        catch (Exception exception) when (exception is ArgumentException or IndexOutOfRangeException)
        {
            throw new InvalidDataException("The LZ4 block is damaged.", exception);
        }

        return output;
    }

    private static int DecompressInto(ReadOnlySpan<byte> source, Span<byte> output)
    {
        var read = 0;
        var written = 0;
        while (read < source.Length)
        {
            var token = source[read++];

            var literalLength = ReadLength(source, ref read, token >> 4);
            source.Slice(read, literalLength).CopyTo(output[written..]);
            read += literalLength;
            written += literalLength;
            if (read == source.Length)
            {
                break;
            }

            var distance = source[read] | (source[read + 1] << 8);
            read += 2;
            var matchLength = ReadLength(source, ref read, token & 0x0f) + MinimumMatchLength;
            if (distance == 0 || distance > written)
            {
                throw new InvalidDataException("The LZ4 block copies from before its start.");
            }

            CopyMatch(output, written, distance, matchLength);
            written += matchLength;
        }

        return written;
    }

    private static int ReadLength(ReadOnlySpan<byte> source, ref int read, int length)
    {
        if (length != ExtendedLength)
        {
            return length;
        }

        byte next;
        do
        {
            next = source[read++];
            length += next;
        }
        while (next == byte.MaxValue);

        return length;
    }

    private static void CopyMatch(Span<byte> output, int written, int distance, int length)
    {
        if (distance >= length)
        {
            output.Slice(written - distance, length).CopyTo(output[written..]);
            return;
        }

        for (var index = written; index < written + length; index++)
        {
            output[index] = output[index - distance];
        }
    }
}
