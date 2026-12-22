using System.CommandLine;
using System.Globalization;
using Gareth.Tools.Database;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class DumpCommand
{
    public const string ArchiveExtension = ".archive.gz";
    private const string MissingDocker = "Docker was not found. Install it and start the server with start first.";

    public static Command Create(IFileSystemProvider files, IProcessProvider processes, TimeProvider timeProvider)
    {
        var outputOption = new Option<string?>("--output")
        {
            Description = $"Where to write the dump. By default, a file named for the time in {ServerFolder.BackupsDirectory} next to the settings file.",
        };
        var settingsOption = SettingsOption.Create();

        var command = new Command("dump", "Save every player in the running server's database to one compressed file, which restore can load.")
        {
            outputOption,
            settingsOption,
        };

        command.SetAction((parseResult, cancellationToken) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            return new OperatorRun(output) { DescribeMissing = _ => MissingDocker }.RunAsync(async () =>
            {
                var folder = ServerFolder.Of(parseResult.GetRequiredValue(settingsOption));
                var path = await RunAsync(files, new ServerDatabase(processes, folder, output), folder, parseResult.GetValue(outputOption), "gareth", timeProvider, cancellationToken);
                await output.WriteLineAsync($"Saved the players to {path}");
                await output.WriteLineAsync("Keep a copy on another computer: it is the only way back if this one fails.");
                return ExitCodes.Succeeded;
            });
        });

        return command;
    }

    internal static async Task<string> RunAsync(
        IFileSystemProvider files,
        ServerDatabase database,
        ServerFolder folder,
        string? outputPath,
        string prefix,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var path = Path.GetFullPath(outputPath ?? Path.Combine(
            folder.Backups,
            $"{prefix}-{timeProvider.GetUtcNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}{ArchiveExtension}"));
        var partial = path + ".partial";
        try
        {
            await using (var stream = files.Create(partial))
            {
                await database.DumpAsync(stream, cancellationToken);
            }

            files.Move(partial, path);
            return path;
        }
        catch
        {
            files.Delete(partial);
            throw;
        }
    }
}
