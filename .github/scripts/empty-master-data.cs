#!/usr/bin/env dotnet
#:project ../../src/Gareth.Shared/Gareth.Shared.csproj

using Gareth.Scripts.Providers;
using Gareth.Shared.MasterData;

var directory = MasterDataFileProvider.CreateDirectory(args[0]);
foreach (var table in MasterTableLayouts.Version1131)
{
    MasterDataFileProvider.WriteFile(Path.Combine(directory, $"{table.Name}.json"), "[]\n");
}

MasterDataFileProvider.WriteFile(Path.Combine(directory, MasterTableLayouts.LayoutsFile), MasterTableLayouts.TextOf(MasterTableLayouts.Version1131));
Console.WriteLine($"Wrote {MasterTableLayouts.Version1131.Count} empty tables to {directory}");

namespace Gareth.Scripts.Providers
{
    file static class MasterDataFileProvider
    {
        public static string CreateDirectory(string directory) => Directory.CreateDirectory(directory).FullName;

        public static void WriteFile(string path, string contents) => File.WriteAllText(path, contents);
    }
}
