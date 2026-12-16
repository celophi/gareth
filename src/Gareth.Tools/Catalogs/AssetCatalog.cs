using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace Gareth.Tools.Catalogs;

public static class AssetCatalog
{
    private const string BundleProvider = "GarethAssetBundleProvider";
    private const int EntryLength = 7 * sizeof(int);
    private const int ProviderField = 1 * sizeof(int);
    private const int OptionsField = 4 * sizeof(int);
    private const byte JsonObjectType = 7;

    public static byte[] PasswordFor(string catalogHash) => Encoding.UTF8.GetBytes(catalogHash.Reverse().ToArray());

    public static IReadOnlyList<CatalogBundle> ReadBundles(byte[] catalog)
    {
        try
        {
            using var document = JsonDocument.Parse(catalog);
            var root = document.RootElement;
            var ids = root.GetProperty("m_InternalIds").EnumerateArray().Select(id => id.GetString()!).ToList();
            var provider = root.GetProperty("m_ProviderIds").EnumerateArray().Select(id => id.GetString()).ToList().IndexOf(BundleProvider);
            var options = root.GetProperty("m_ExtraDataString").GetBytesFromBase64();
            var entries = root.GetProperty("m_EntryDataString").GetBytesFromBase64();

            var bundles = new List<CatalogBundle>();
            var count = Int32At(entries, 0);
            for (var index = 0; index < count; index++)
            {
                var entry = sizeof(int) + (index * EntryLength);
                if (Int32At(entries, entry + ProviderField) == provider)
                {
                    bundles.Add(ReadBundle(ids[Int32At(entries, entry)], ReadOptions(options, Int32At(entries, entry + OptionsField))));
                }
            }

            return bundles;
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or FormatException or ArgumentException or IndexOutOfRangeException)
        {
            throw new InvalidDataException("The asset catalog is damaged.", exception);
        }
    }

    private static CatalogBundle ReadBundle(string id, string options)
    {
        using var document = JsonDocument.Parse(options);
        return new CatalogBundle(
            id.TrimStart('/'),
            document.RootElement.GetProperty("m_Hash").GetString()!,
            document.RootElement.GetProperty("m_BundleName").GetString()!);
    }

    private static string ReadOptions(byte[] data, int position)
    {
        if (data[position] != JsonObjectType)
        {
            throw new InvalidDataException($"The asset catalog has options of type {data[position]}, which is not supported.");
        }

        position++;
        position += sizeof(byte) + data[position];
        position += sizeof(byte) + data[position];
        return Encoding.Unicode.GetString(data, position + sizeof(int), Int32At(data, position));
    }

    private static int Int32At(byte[] data, int position) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));
}
