using System.Text;
using System.Text.Json;

namespace Gareth.Tools.Tests.Common;

public static class SyntheticCatalog
{
    public static byte[] Create(params (string Hash, string DownloadName, string CacheName)[] bundles) =>
        Create(optionsType: 7, bundles);

    public static byte[] Create(byte optionsType, params (string Hash, string DownloadName, string CacheName)[] bundles)
    {
        var options = new MemoryStream();
        var entries = new MemoryStream();
        entries.Write(BitConverter.GetBytes(bundles.Length + 1));
        WriteEntry(entries, id: 0, provider: 1, options: -1);
        for (var index = 0; index < bundles.Length; index++)
        {
            WriteEntry(entries, index + 1, provider: 0, (int)options.Length);
            var json = Encoding.Unicode.GetBytes(JsonSerializer.Serialize(new { m_Hash = bundles[index].Hash, m_BundleName = bundles[index].CacheName }));
            options.Write([optionsType, 3, .. "asm"u8, 5, .. "class"u8, .. BitConverter.GetBytes(json.Length), .. json]);
        }

        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            m_ProviderIds = new[] { "GarethAssetBundleProvider", "BundledAssetProvider" },
            m_InternalIds = bundles.Select(bundle => $"/{bundle.Hash}/{bundle.DownloadName}").Prepend("Assets/An.asset"),
            m_EntryDataString = Convert.ToBase64String(entries.ToArray()),
            m_ExtraDataString = Convert.ToBase64String(options.ToArray()),
        });
    }

    private static void WriteEntry(MemoryStream entries, int id, int provider, int options)
    {
        foreach (var value in new[] { id, provider, -1, 0, options, 0, 0 })
        {
            entries.Write(BitConverter.GetBytes(value));
        }
    }
}
