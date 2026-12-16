using Gareth.Tools.Commands;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;

using var client = new HttpClient();

return await GarethToolsCommand.Create(
        new FileSystemProvider(),
        KnownApks.All,
        ClientPatches.ByVersion,
        ServerDataSources.ByVersion,
        TimeProvider.System,
        new ProcessProvider(),
        new WebProvider(client))
    .Parse(args)
    .InvokeAsync();
