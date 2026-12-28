using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Database;

public sealed class ServerDatabase(IProcessProvider processes, ServerFolder folder, TextWriter output)
{
    public const string User = "gareth";
    public const string Service = "mongodb";
    public const string ServerService = "server";
    public const string RestoreFileInContainer = "/tmp/gareth-restore.archive.gz";
    public const int WrongPasswordExitCode = 2;

    public const string EnsureUserScript = """
        const password = process.env.GARETH_DATABASE_PASSWORD;
        const admin = db.getSiblingDB('admin');
        let signedIn = false;
        try { signedIn = admin.auth('gareth', password).ok === 1; } catch (error) { signedIn = false; }
        if (!signedIn) {
          try {
            admin.createUser({ user: 'gareth', pwd: password, roles: [{ role: 'root', db: 'admin' }] });
            print('Added the database user gareth.');
          } catch (error) {
            print(error.message);
            quit(2);
          }
        }
        quit(0);
        """;

    private const string Uri =
        "mongodb://${GARETH_DATABASE_PASSWORD:+gareth:$GARETH_DATABASE_PASSWORD@}localhost:27017/gareth${GARETH_DATABASE_PASSWORD:+?authSource=admin}";

    public const string DumpScript = $"mongodump --uri \"{Uri}\" --archive --gzip --excludeCollection=receivedRequests --quiet";

    public const string RestoreScript =
        $"mongosh \"{Uri}\" --quiet --eval \"db.settings.deleteOne({{ _id: 'calendar' }})\" && "
        + $"mongorestore --uri \"{Uri}\" --archive={RestoreFileInContainer} --gzip --drop --nsInclude='gareth.*' --quiet; "
        + $"status=$?; rm -f {RestoreFileInContainer}; exit $status";

    private string[] Compose => ["compose", "--project-directory", folder.Root, "--file", folder.Compose];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var result = await processes.RunAsync("docker", [.. Compose, "up", "--detach", "--wait", Service], output, cancellationToken);
        if (!result.Succeeded)
        {
            throw new OperatorException("Docker could not start the database. Its own message is above. Is Docker running?");
        }
    }

    public async Task EnsureUserAsync(CancellationToken cancellationToken)
    {
        var result = await processes.RunAsync(
            "docker", [.. Compose, "exec", "-T", Service, "mongosh", "--quiet", "--eval", EnsureUserScript], output, cancellationToken);
        if (result.ExitCode == WrongPasswordExitCode)
        {
            throw new OperatorException(
                $"The database already has its user, with another password than {ServerSettings.DatabasePassword} in .env. "
                + "Put back the password it had, and start again.");
        }

        if (!result.Succeeded)
        {
            throw new OperatorException("The database did not answer. Its own message is above. Run docker compose logs mongodb to see why.");
        }
    }

    public async Task DumpAsync(Stream destination, CancellationToken cancellationToken)
    {
        var result = await processes.StreamAsync(
            "docker",
            [.. Compose, "exec", "-T", Service, "sh", "-c", DumpScript],
            (stream, token) => stream.CopyToAsync(destination, token),
            cancellationToken);
        if (!result.Succeeded)
        {
            await output.WriteLineAsync(result.Output);
            throw new OperatorException("The database could not be dumped. Is the server running? Start it with start.");
        }
    }

    public async Task RestoreAsync(string archive, CancellationToken cancellationToken)
    {
        await RunAsync([.. Compose, "stop", ServerService], "Docker could not stop the server.", cancellationToken);
        try
        {
            await RunAsync([.. Compose, "cp", archive, $"{Service}:{RestoreFileInContainer}"], "Docker could not copy the dump to the database.", cancellationToken);
            await RunAsync([.. Compose, "exec", "-T", Service, "sh", "-c", RestoreScript], "The database could not load the dump.", cancellationToken);
        }
        finally
        {
            await RunAsync([.. Compose, "start", ServerService], "Docker could not start the server again.", cancellationToken);
        }
    }

    private async Task RunAsync(string[] arguments, string failure, CancellationToken cancellationToken)
    {
        var result = await processes.RunAsync("docker", arguments, output, cancellationToken);
        if (!result.Succeeded)
        {
            throw new OperatorException($"{failure} Its own message is above.");
        }
    }
}
