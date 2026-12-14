using System.CommandLine;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class GarethToolsCommand
{
    public static RootCommand Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownOriginal> knownOriginals,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        TimeProvider timeProvider) =>
        new("Tools for running a Gareth server: check your originals, make the server's keys, and patch the client.")
        {
            VerifyCommand.Create(files, knownOriginals),
            KeygenCommand.Create(files),
            PatchCommand.Create(files, knownOriginals, patchSets, timeProvider),
        };
}
