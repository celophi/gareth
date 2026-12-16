namespace Gareth.Api.Protocol;

public static class MaintenanceCodec
{
    private const uint Multiplier = 0x015A4E35;

    public static byte[] Apply(ReadOnlySpan<byte> data)
    {
        var output = new byte[data.Length];
        uint state = 0;

        for (var i = 0; i < data.Length; i++)
        {
            state = unchecked((state * Multiplier) + 1);
            output[i] = (byte)(data[i] ^ (state & 0xFF));
        }

        return output;
    }
}
