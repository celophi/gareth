using Gareth.Shared.MasterData;

namespace Gareth.Infrastructure.Providers.MasterData;

internal static class MasterDataCheck
{
    private const string Rebuild = "Run ./gareth start, which rebuilds it from your APK. Players are not changed.";

    public static void Ensure(string directory, IReadOnlyList<MasterTableLayout> tables)
    {
        if (!Directory.Exists(directory))
        {
            throw new InvalidOperationException($"There is no master data in {directory}. {Rebuild}");
        }

        var layouts = Path.Combine(directory, MasterTableLayouts.LayoutsFile);
        if (!File.Exists(layouts) || File.ReadAllText(layouts) != MasterTableLayouts.TextOf(tables))
        {
            throw new InvalidOperationException($"The master data in {directory} was built for another version of Gareth. {Rebuild}");
        }

        var missing = tables.Where(table => !File.Exists(Path.Combine(directory, $"{table.Name}.json"))).Select(table => table.Name).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException($"The master data in {directory} lacks {string.Join(", ", missing)}. {Rebuild}");
        }
    }
}
