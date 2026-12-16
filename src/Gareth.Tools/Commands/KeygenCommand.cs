using System.CommandLine;
using Gareth.Tools.Keys;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class KeygenCommand
{
    public const string PathInDataFolder = "keys/response-signing.pem";
    public const string DefaultPath = $"data/server/{PathInDataFolder}";

    public static Command Create(IFileSystemProvider files)
    {
        var outputOption = new Option<string>("--output")
        {
            Description = "Where to write the private key.",
            DefaultValueFactory = _ => DefaultPath,
        };
        var forceOption = new Option<bool>("--force")
        {
            Description = "Replace an existing key. Every patched client must then be patched again.",
        };

        var command = new Command("keygen", "Make the private key the server signs its responses with.")
        {
            outputOption,
            forceOption,
        };

        command.SetAction((parseResult, cancellationToken) => RunAsync(
            files,
            parseResult.GetRequiredValue(outputOption),
            parseResult.GetValue(forceOption),
            parseResult.InvocationConfiguration.Output,
            cancellationToken));

        return command;
    }

    internal static async Task<int> RunAsync(
        IFileSystemProvider files, string path, bool force, TextWriter output, CancellationToken cancellationToken)
    {
        if (files.FileExists(path) && !force)
        {
            var existingPem = await files.ReadAllTextAsync(path, cancellationToken);
            await output.WriteLineAsync($"Kept the existing key at {Path.GetFullPath(path)}, fingerprint {ResponseSigningKey.FingerprintOf(existingPem)}.");
            await output.WriteLineAsync("Clients patched with it keep working. Pass --force to replace it, then patch every client again.");
            return ExitCodes.Succeeded;
        }

        var pem = ResponseSigningKey.GeneratePem();
        await files.WriteAllTextAsync(path, pem, cancellationToken);

        await output.WriteLineAsync($"Wrote a new key to {Path.GetFullPath(path)}, fingerprint {ResponseSigningKey.FingerprintOf(pem)}.");
        await output.WriteLineAsync("Keep it private. Set Signing:PrivateKeyPath to it, and patch your clients with it.");
        return ExitCodes.Succeeded;
    }
}
