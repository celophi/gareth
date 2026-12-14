using Gareth.Tools.Commands;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

return await GarethToolsCommand.Create(new FileSystemProvider(), KnownOriginals.All, ClientPatches.ByVersion, TimeProvider.System).Parse(args).InvokeAsync();
