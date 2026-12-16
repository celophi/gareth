using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Gareth.Tools.Android;

internal sealed class LengthPrefixedReader(byte[] data)
{
    private int _position;

    public bool HasMore => _position < data.Length;

    public byte[] Next()
    {
        if (data.Length - _position < 4)
        {
            throw new CryptographicException("A length-prefixed field is cut short.");
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(_position));
        if (length < 0 || length > data.Length - _position - 4)
        {
            throw new CryptographicException("A length-prefixed field is longer than its container.");
        }

        var value = data.AsSpan(_position + 4, length).ToArray();
        _position += 4 + length;
        return value;
    }
}
