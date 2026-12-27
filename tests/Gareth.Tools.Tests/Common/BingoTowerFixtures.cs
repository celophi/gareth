using System.Text;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;

namespace Gareth.Tools.Tests.Common;

public static class BingoTowerFixtures
{
    public const string BundleEntry = "assets/assetpack/synthetic-master.bundle";
    public static readonly byte[] Password = Enumerable.Range(0, 64).Select(value => (byte)value).ToArray();

    public static ServerDataSource Source(int passwordOffset) =>
        new(BundleEntry, passwordOffset, [], "synthetic", "synthetic");

    public static byte[] Bundle(int flags = SyntheticBundle.Lz4)
    {
        var missions = SyntheticMasterTable.Create(9,
            Mission(8001050045, "210040001202"),
            Mission(8001050055, "210040001210"),
            Mission(123456789, "invented-quest"));
        var cells = SyntheticMasterTable.Create(2,
            Cell(8004200055),
            Cell(8004200065),
            new Dictionary<int, object> { [0] = "invented-release-value", [1] = 123456789L });
        return SyntheticBundle.Create(new Dictionary<string, byte[]>
        {
            ["Assets/AssetBundles/Master/MasterMission.bytes"] = SyntheticMasterTable.Encrypt(missions, Password),
            ["Assets/AssetBundles/Master/MasterBingoMissionCell.bytes"] = SyntheticMasterTable.Encrypt(cells, Password),
            ["Assets/AssetBundles/Master/Other.bytes"] = Encoding.UTF8.GetBytes("unrelated synthetic text"),
        }, flags);
    }

    public static (Dictionary<string, byte[]> Entries, ServerDataSource Source) ApkEntries()
    {
        var entries = SyntheticApk.Entries();
        var metadata = entries[ClientPatches.MetadataEntry];
        entries[ClientPatches.MetadataEntry] = [.. metadata, .. Password];
        entries[BundleEntry] = Bundle();
        return (entries, Source(metadata.Length));
    }

    private static Dictionary<int, object> Mission(long id, string quest) => new()
    {
        [0] = "release.event_tower2_start",
        [1] = id,
        [8] = quest,
    };

    private static Dictionary<int, object> Cell(long id) => new()
    {
        [0] = "release.event_tower2_start",
        [1] = id,
    };
}
