using System.CommandLine;
using Gareth.Tools.Commands;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Common;

public static class ToolRunner
{
    public static Task<(int ExitCode, string Output)> RunAsync(IReadOnlyList<KnownApk> knownApks, params string[] args) =>
        RunAsync(knownApks, ClientPatches.ByVersion, args);

    public static Task<(int ExitCode, string Output)> RunAsync(
        IReadOnlyList<KnownApk> knownApks, IReadOnlyDictionary<string, ClientPatchSet> patchSets, params string[] args) =>
        RunAsync(knownApks, patchSets, ServerDataSources.ByVersion, args);

    public static Task<(int ExitCode, string Output)> RunAsync(
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        IReadOnlyDictionary<string, ServerDataSource> dataSources,
        params string[] args) =>
        RunAsync(knownApks, patchSets, dataSources, new StubProcessProvider(_ => new ProcessResult(0, string.Empty)), new StubWebProvider(_ => true), args);

    public static async Task<(int ExitCode, string Output)> RunAsync(
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        IReadOnlyDictionary<string, ServerDataSource> dataSources,
        IProcessProvider processes,
        IWebProvider web,
        params string[] args)
    {
        using var output = new StringWriter();
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));
        var exitCode = await GarethToolsCommand.Create(new FileSystemProvider(), knownApks, patchSets, dataSources, time, processes, web)
            .Parse(args)
            .InvokeAsync(new InvocationConfiguration { Output = output }, TestContext.Current.CancellationToken);

        return (exitCode, output.ToString());
    }
}
