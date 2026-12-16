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
        TimeProvider timeProvider) =>
        new("Tools for running a Gareth server: check your originals, make the server's keys and data, and patch the client.")
        {
            VerifyCommand.Create(files, knownApks, dataSources),
            KeygenCommand.Create(files),
            PrepareCommand.Create(files, knownApks, dataSources),
            PatchCommand.Create(files, knownApks, patchSets, timeProvider),
        };
}
