using Gareth.Tools.MasterData;
using Gareth.Tools.Preparing;
using Gareth.Tools.Unity;

namespace Gareth.Tools.Patching;

public static class BingoTowerClientPatch
{
    private const string Tower2Release = "release.event_tower2_start";
    private const string Tower1Release = "release.event_tower1_close";

    public static byte[] Apply(byte[] bundle, byte[] metadata, ServerDataSource source)
    {
        var passwordEnd = source.MasterPasswordOffset + ServerDataSource.MasterPasswordLength;
        if (metadata.Length < passwordEnd)
        {
            throw new InvalidDataException("global-metadata.dat is too short to hold the master data password.");
        }

        var password = metadata.AsSpan(source.MasterPasswordOffset, ServerDataSource.MasterPasswordLength).ToArray();
        var files = UnityBundle.ReadFiles(bundle);
        var serialized = files.Keys.Where(path => path.StartsWith("CAB-", StringComparison.Ordinal)).ToList();
        if (serialized.Count != 1)
        {
            throw new InvalidDataException($"Expected one serialized CAB file in the master bundle; found {serialized.Count}.");
        }

        var tables = new Dictionary<string, Func<byte[], byte[]>>
        {
            ["MasterMission"] = encrypted => ReplaceTable(encrypted, password, table =>
            {
                table.ReplaceText(8001050045, 1, 0, Tower2Release, Tower1Release);
                table.ReplaceText(8001050045, 1, 8, "210040001202", "210040001102");
                table.ReplaceText(8001050055, 1, 0, Tower2Release, Tower1Release);
                table.ReplaceText(8001050055, 1, 8, "210040001210", "210040001110");
            }),
            ["MasterBingoMissionCell"] = encrypted => ReplaceTable(encrypted, password, table =>
            {
                table.ReplaceText(8004200055, 1, 0, Tower2Release, Tower1Release);
                table.ReplaceText(8004200065, 1, 0, Tower2Release, Tower1Release);
            }),
        };

        return UnityBundle.ReplaceFiles(bundle, new Dictionary<string, Func<byte[], byte[]>>
        {
            [serialized[0]] = file => SerializedFile.ReplaceTextAssets(file, tables),
        });
    }

    private static byte[] ReplaceTable(byte[] encrypted, byte[] password, Action<MasterTable> replace)
    {
        var plain = MasterDataCipher.Decrypt(encrypted, password);
        replace(new MasterTable(plain));
        return MasterDataCipher.ReEncrypt(encrypted, password, plain);
    }
}
