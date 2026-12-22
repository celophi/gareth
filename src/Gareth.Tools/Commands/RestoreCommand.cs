using System.CommandLine;
using Gareth.Tools.Database;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class RestoreCommand
{
    private const string MissingDocker = "Docker was not found. Install it and start the server with start first.";

    public static Command Create(IFileSystemProvider files, IProcessProvider processes, TimeProvider timeProvider)
    {
        var archiveArgument = new Argument<string>("dump")
        {
            Description = "The file dump made.",
        };
        var yesOption = new Option<bool>("--yes")
        {
            Description = "Replace the players without asking. Without it, restore only says what it would do.",
        };
        var settingsOption = SettingsOption.Create();

        var command = new Command("restore", "Replace every player in the running server's database with the ones in a dump. The players it replaces are dumped first.")
        {
            archiveArgument,
            yesOption,
            settingsOption,
        };

        command.SetAction((parseResult, cancellationToken) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            return new OperatorRun(output) { DescribeMissing = _ => MissingDocker }.RunAsync(async () =>
            {
                var archive = Path.GetFullPath(parseResult.GetRequiredValue(archiveArgument));
                if (!files.FileExists(archive))
                {
                    throw new OperatorException($"There is no dump at {archive}.");
                }

                if (!parseResult.GetValue(yesOption))
                {
                    await output.WriteLineAsync($"This replaces every player on the server with the ones in {archive}, and stops the server while it does.");
                    await output.WriteLineAsync("Run it again with --yes to go ahead.");
                    return ExitCodes.Failed;
                }

                var folder = ServerFolder.Of(parseResult.GetRequiredValue(settingsOption));
                var database = new ServerDatabase(processes, folder, output);
                var before = await DumpCommand.RunAsync(files, database, folder, null, "gareth-before-restore", timeProvider, cancellationToken);
                await output.WriteLineAsync($"Saved the players it replaces to {before}");

                await database.RestoreAsync(archive, cancellationToken);
                await output.WriteLineAsync($"Restored the players from {archive}. The server is starting again.");
                return ExitCodes.Succeeded;
            });
        });

        return command;
    }
}
