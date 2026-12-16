using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Keys;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class PatchCommand
{
    public const string DefaultSigningKeyPath = "data/client/apk-signing.pem";
    public const string DefaultOutputDirectory = "data/client";
    public const string PatchedSuffix = "_gareth.apk";

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        TimeProvider timeProvider)
    {
        var serverOption = new Option<string?>("--server")
        {
            Description = "The address phones reach the server at, such as http://203.0.113.7:8900. At most 34 characters. By default, the one given to start.",
        };
        var apkOption = new Option<string?>("--apk")
        {
            Description = "The original APK. By default, the one given to start, or else the one in --originals.",
        };
        var originalsOption = new Option<string>("--originals")
        {
            Description = "The folder to look for the original APK in.",
            DefaultValueFactory = _ => VerifyCommand.DefaultDirectory,
        };
        var responseKeyOption = new Option<string?>("--response-key")
        {
            Description = $"The server's response-signing private key, made by start or keygen. By default, {KeygenCommand.DefaultPath}.",
        };
        var signingKeyOption = new Option<string>("--signing-key")
        {
            Description = "The key the APK is signed with. Made on first use. Keep it: players can only update to an APK signed with the same key.",
            DefaultValueFactory = _ => DefaultSigningKeyPath,
        };
        var outputOption = new Option<string?>("--output")
        {
            Description = $"Where to write the patched APK. By default, in {DefaultOutputDirectory}.",
        };

        var settingsOption = SettingsOption.Create();

        var command = new Command("patch", "Build the client APK for your server from the original.")
        {
            serverOption,
            apkOption,
            originalsOption,
            responseKeyOption,
            signingKeyOption,
            outputOption,
            settingsOption,
        };

        command.SetAction((parseResult, cancellationToken) => new PatchRun(files, knownApks, patchSets, timeProvider, parseResult.InvocationConfiguration.Output)
            .RunAsync(
                parseResult.GetValue(serverOption),
                parseResult.GetValue(apkOption),
                parseResult.GetRequiredValue(originalsOption),
                parseResult.GetValue(responseKeyOption),
                parseResult.GetRequiredValue(signingKeyOption),
                parseResult.GetValue(outputOption),
                parseResult.GetRequiredValue(settingsOption),
                cancellationToken));

        return command;
    }

    private sealed class PatchRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        TimeProvider timeProvider,
        TextWriter output)
    {
        private readonly CompatibilityWarnings _warnings = new(output);

        public async Task<int> RunAsync(
            string? server,
            string? apk,
            string originals,
            string? responseKeyPath,
            string signingKeyPath,
            string? outputPath,
            string settingsPath,
            CancellationToken cancellationToken)
        {
            try
            {
                var remembered = await ServerSettings.LoadAsync(files, settingsPath, cancellationToken);
                var address = server ?? remembered[ServerSettings.Address] ?? throw new PatchException(
                    "Say where phones will reach the server with --server, or run start first, which remembers it.");
                var keyPath = responseKeyPath ?? (remembered[ServerSettings.Data] is { } data
                    ? Path.Combine(Path.GetFullPath(data, Path.GetDirectoryName(Path.GetFullPath(settingsPath))!), KeygenCommand.PathInDataFolder)
                    : KeygenCommand.DefaultPath);
                var settings = new PatchSettings(ServerAddress.Parse(address), await ResponsePublicKeyAsync(keyPath, cancellationToken));
                var original = await new ApkFinder(files, knownApks).FindAsync(apk ?? remembered[ServerSettings.Apk], originals, cancellationToken);
                await _warnings.CheckAsync(original);
                using var signingKey = await SigningKeyAsync(signingKeyPath, cancellationToken);
                var name = original.IsSupported ? original.Target.StandardFileName : original.Path;
                var destination = outputPath ?? Path.Combine(DefaultOutputDirectory, $"{Path.GetFileNameWithoutExtension(name)}{PatchedSuffix}");

                var patches = patchSets.TryGetValue(original.Target.Version, out var set)
                    ? set
                    : throw new PatchException($"There are no patches for version {original.Target.Version}.");

                await output.WriteLineAsync($"Patching {Path.GetFullPath(original.Path)} for {settings.Server.BaseUrl}");
                return await BuildAsync(original.Path, destination, patches, settings, signingKey, cancellationToken);
            }
            catch (Exception exception) when (exception is PatchException or OriginalNotFoundException or InvalidDataException or CryptographicException
                || (_warnings.Any && exception is not OperationCanceledException))
            {
                await _warnings.WriteFailureAsync(exception);
                return ExitCodes.Failed;
            }
        }

        private async Task<int> BuildAsync(
            string apkPath, string destination, ClientPatchSet patches, PatchSettings settings, ApkSigningKey signingKey, CancellationToken cancellationToken)
        {
            var partial = destination + ".partial";
            IReadOnlyList<string> errors;
            await using var original = files.OpenRead(apkPath);
            try
            {
                await using var patched = files.Create(partial);
                ApkPatcher.Patch(original, patched, patches, settings, signingKey);
                await output.WriteLineAsync("Checking the patched APK against the original");
                errors = ApkCheck.Compare(original, patched, patches, settings, signingKey);
            }
            catch
            {
                files.Delete(partial);
                throw;
            }

            if (errors.Count > 0)
            {
                files.Delete(partial);
                foreach (var error in errors)
                {
                    await output.WriteLineAsync($"  {error}");
                }

                await output.WriteLineAsync("The patched APK failed its check, so it was not kept.");
                return ExitCodes.Failed;
            }

            files.Move(partial, destination);
            await WriteSummaryAsync(destination, patches, settings, signingKey, cancellationToken);
            return ExitCodes.Succeeded;
        }

        private async Task WriteSummaryAsync(
            string destination, ClientPatchSet patches, PatchSettings settings, ApkSigningKey signingKey, CancellationToken cancellationToken)
        {
            foreach (var patch in patches.Code)
            {
                await output.WriteLineAsync($"  code      {patch.Name}");
            }

            foreach (var patch in patches.Dex)
            {
                await output.WriteLineAsync($"  dex       {patch.Name}");
            }

            foreach (var literal in patches.LiteralsFor(settings))
            {
                await output.WriteLineAsync($"  literal   {literal.Name}");
            }

            await output.WriteLineAsync($"  manifest  {patches.Manifest.Name}");
            await output.WriteLineAsync($"  boot      {BootConfig.BuildDateKey}");

            string sha256;
            await using (var stream = files.OpenRead(destination))
            {
                sha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));
            }

            await output.WriteLineAsync($"Wrote {Path.GetFullPath(destination)}");
            await output.WriteLineAsync($"  SHA-256               {sha256}");
            await output.WriteLineAsync($"  signed with           {signingKey.Fingerprint}");
            await output.WriteLineAsync($"  checks responses with {ResponseSigningKey.FingerprintOfPublicKey(settings.ResponsePublicKey)}");
        }

        private async Task<string> ResponsePublicKeyAsync(string path, CancellationToken cancellationToken)
        {
            if (!files.FileExists(path))
            {
                throw new PatchException($"There is no response-signing key at {Path.GetFullPath(path)}. Make one with start or keygen.");
            }

            return ResponseSigningKey.PublicKeyOf(await files.ReadAllTextAsync(path, cancellationToken));
        }

        private async Task<ApkSigningKey> SigningKeyAsync(string path, CancellationToken cancellationToken)
        {
            if (files.FileExists(path))
            {
                return ApkSigningKey.Load(await files.ReadAllTextAsync(path, cancellationToken));
            }

            var (key, pem) = ApkSigningKey.Create(timeProvider);
            await files.WriteAllTextAsync(path, pem, cancellationToken);
            await output.WriteLineAsync($"Made a new APK signing key at {Path.GetFullPath(path)}. Keep it, and keep it private:");
            await output.WriteLineAsync("players can only update to an APK signed with the same key.");
            return key;
        }
    }
}
