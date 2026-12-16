using System.Buffers.Binary;
using System.Text;

namespace Gareth.Tools.Unity;

public sealed class UnityReader(byte[] data, bool bigEndian)
{
    public int Position { get; private set; }

    public void MoveTo(long position)
    {
        if (position < 0 || position > data.Length)
        {
            throw new InvalidDataException($"The Unity file refers to byte {position}, outside its {data.Length} bytes.");
        }

        Position = (int)position;
    }

    public void Align(int alignment) => MoveTo((Position + alignment - 1L) / alignment * alignment);

    public void Skip(long length) => MoveTo(Position + length);

    public ReadOnlySpan<byte> Bytes(int length)
    {
        if (length < 0)
        {
            throw new InvalidDataException($"The Unity file has a negative length at byte {Position}.");
        }

        var start = Position;
        Skip(length);
        return data.AsSpan(start, length);
    }

    public byte Byte() => Bytes(1)[0];

    public short Int16() => bigEndian ? BinaryPrimitives.ReadInt16BigEndian(Bytes(2)) : BinaryPrimitives.ReadInt16LittleEndian(Bytes(2));

    public int Int32() => bigEndian ? BinaryPrimitives.ReadInt32BigEndian(Bytes(4)) : BinaryPrimitives.ReadInt32LittleEndian(Bytes(4));

    public long Int64() => bigEndian ? BinaryPrimitives.ReadInt64BigEndian(Bytes(8)) : BinaryPrimitives.ReadInt64LittleEndian(Bytes(8));

    public string NullTerminatedText()
    {
        var length = data.AsSpan(Position).IndexOf((byte)0);
        if (length < 0)
        {
            throw new InvalidDataException($"The Unity file has text without an end at byte {Position}.");
        }

        var text = Encoding.UTF8.GetString(Bytes(length));
        Skip(1);
        return text;
    }

    public ReadOnlySpan<byte> AlignedBytes()
    {
        var bytes = Bytes(Int32());
        Align(4);
        return bytes;
    }

    public string AlignedText() => Encoding.UTF8.GetString(AlignedBytes());
}
