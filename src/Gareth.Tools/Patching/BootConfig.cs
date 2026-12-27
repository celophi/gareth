using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Gareth.Tools.Patching;

public static class BootConfig
{
    public const string BuildDateKey = "buildDate";

    public static long BuildDateOf(byte[] bootConfig)
    {
        var line = Lines(bootConfig).FirstOrDefault(line => line.StartsWith(BuildDateKey + "=", StringComparison.Ordinal))
            ?? throw new OperatorException($"{ClientPatches.BootConfigEntry} has no {BuildDateKey}.");

        return long.TryParse(line.AsSpan(BuildDateKey.Length + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var buildDate)
            ? buildDate
            : throw new OperatorException($"{ClientPatches.BootConfigEntry} has a {BuildDateKey} that is not a number: {line}");
    }

    public static long BuildDateFor(long originalBuildDate, byte[] patchedMetadata, int bingoTower = 2) =>
        originalBuildDate + 1 + BinaryPrimitives.ReadUInt32LittleEndian(SHA256.HashData(patchedMetadata))
        + (bingoTower == 1 ? 1 : 0);

    public static byte[] WithBuildDate(byte[] bootConfig, long buildDate)
    {
        BuildDateOf(bootConfig);
        var lines = Lines(bootConfig)
            .Select(line => line.StartsWith(BuildDateKey + "=", StringComparison.Ordinal)
                ? $"{BuildDateKey}={buildDate.ToString(CultureInfo.InvariantCulture)}"
                : line);

        return Encoding.UTF8.GetBytes(string.Join('\n', lines));
    }

    private static string[] Lines(byte[] bootConfig) => Encoding.UTF8.GetString(bootConfig).Split('\n');
}
