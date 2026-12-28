using Gareth.Shared.MasterData;

namespace Gareth.Infrastructure.Tests.Common;

internal static class EmptyMasterData
{
    private static readonly Lazy<string> Folder = new(Create);

    public static string Directory => Folder.Value;

    private static string Create()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "no-game-files", "master");
        System.IO.Directory.CreateDirectory(directory);
        foreach (var table in MasterTableLayouts.Version1131)
        {
            File.WriteAllText(Path.Combine(directory, $"{table.Name}.json"), "[]");
        }

        File.WriteAllText(Path.Combine(directory, MasterTableLayouts.LayoutsFile), MasterTableLayouts.TextOf(MasterTableLayouts.Version1131));
        return directory;
    }
}
