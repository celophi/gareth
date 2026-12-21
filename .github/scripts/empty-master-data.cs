#!/usr/bin/env dotnet
#:project ../../src/Gareth.Shared/Gareth.Shared.csproj

using System.Diagnostics.CodeAnalysis;
using Gareth.Shared.MasterData;

[assembly: SuppressMessage("Testability", "BSP0006:Use a provider for the clock, randomness, new GUIDs and files",
    Justification = "This script is build tooling, not production code. Its job is to write files for CI.")]

var directory = Directory.CreateDirectory(args[0]).FullName;
foreach (var table in MasterTableLayouts.Version1131)
{
    File.WriteAllText(Path.Combine(directory, $"{table.Name}.json"), "[]\n");
}

File.WriteAllText(Path.Combine(directory, MasterTableLayouts.LayoutsFile), MasterTableLayouts.TextOf(MasterTableLayouts.Version1131));
Console.WriteLine($"Wrote {MasterTableLayouts.Version1131.Count} empty tables to {directory}");
