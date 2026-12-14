using System.CommandLine;
using Gareth.Tools.Commands;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Common;

public static class ToolRunner
{
    public static Task<(int ExitCode, string Output)> RunAsync(IReadOnlyList<KnownOriginal> knownOriginals, params string[] args) =>
        RunAsync(knownOriginals, ClientPatches.ByVersion, args);

    public static async Task<(int ExitCode, string Output)> RunAsync(
        IReadOnlyList<KnownOriginal> knownOriginals, IReadOnlyDictionary<string, ClientPatchSet> patchSets, params string[] args)
    {
        using var output = new StringWriter();
        var exitCode = await GarethToolsCommand.Create(new FileSystemProvider(), knownOriginals, patchSets, new FixedTimeProvider(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero)))
            .Parse(args)
            .InvokeAsync(new InvocationConfiguration { Output = output }, TestContext.Current.CancellationToken);

        return (exitCode, output.ToString());
    }
}
