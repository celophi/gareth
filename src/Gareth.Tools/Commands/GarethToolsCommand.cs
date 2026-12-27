using System.CommandLine;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class GarethToolsCommand
{
    public static RootCommand Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        IReadOnlyDictionary<string, ServerDataSource> dataSources,
        TimeProvider timeProvider,
        IProcessProvider processes,
        IWebProvider web) =>
        new("Run a Gareth server and play on it: back up the game, start the server, patch the game for it, and deploy the game to a phone.")
        {
            BackupCommand.Create(files, knownApks, dataSources, processes),
            StartCommand.Create(files, knownApks, dataSources, processes, web, timeProvider),
            PatchCommand.Create(files, knownApks, patchSets, dataSources, timeProvider),
            DeployCommand.Create(files, processes),
            DumpCommand.Create(files, processes, timeProvider),
            RestoreCommand.Create(files, processes, timeProvider),
            VerifyCommand.Create(files, knownApks, dataSources),
            KeygenCommand.Create(files),
            PrepareCommand.Create(files, knownApks, dataSources),
        };
}
