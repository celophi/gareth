using System.Formats.Tar;

namespace Gareth.Tools.Tests.Common;

public static class TestTar
{
    public static byte[] Create(string folder, IReadOnlyDictionary<string, byte[]> files, DateTimeOffset modified)
    {
        using var stream = new MemoryStream();
        using (var tar = new TarWriter(stream, TarEntryFormat.Gnu, leaveOpen: true))
        {
            tar.WriteEntry(new GnuTarEntry(TarEntryType.Directory, $"{folder}/"));
            foreach (var (name, contents) in files)
            {
                tar.WriteEntry(new GnuTarEntry(TarEntryType.RegularFile, $"{folder}/{name}")
                {
                    DataStream = new MemoryStream(contents),
                    ModificationTime = modified,
                });
            }
        }

        return stream.ToArray();
    }
}
