using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Keys;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Preparing;
using Gareth.Tools.Providers;
using Gareth.Tools.Settings;

namespace Gareth.Tools.Commands;

public static class PatchCommand
{
    public const string PatchedSuffix = "_gareth.apk";

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        IReadOnlyDictionary<string, ServerDataSource> dataSources,
        TimeProvider timeProvider)
    {
        var serverOption = new Option<string?>("--server")
        {
            Description = "The address phones reach the server at, such as http://203.0.113.7:8900 or https://play.example.net. At most 34 characters. By default, the one given to start.",
        };
        var apkOption = new Option<string?>("--apk")
        {
            Description = "The original APK. By default, the one given to start, or else the one in --originals.",
        };
        var originalsOption = new Option<string?>("--originals")
        {
            Description = $"The folder to look for the original APK in. By default, {ServerFolder.OriginalsDirectory} next to the settings file.",
        };
        var responseKeyOption = new Option<string?>("--response-key")
        {
            Description = $"The server's response-signing private key, made by start or keygen. By default, the one in the server's data folder.",
        };
        var signingKeyOption = new Option<string?>("--signing-key")
        {
            Description = "The key the APK is signed with. Made on first use. Keep it: players can only update to an APK signed with the same key. "
                + $"By default, {ServerFolder.ClientDirectory}/{ServerFolder.SigningKeyFile} next to the settings file.",
        };
        var outputOption = new Option<string?>("--output")
        {
            Description = $"Where to write the patched APK. By default, in {ServerFolder.ClientDirectory} next to the settings file.",
        };
        var bingoTowerOption = new Option<string?>("--bingo-tower")
        {
            Description = "The Newbie Bingo Tower season: 1 for Tower 1 quests, or 2 for the original Tower 2 quests (default). Rebuild the APK when changing seasons.",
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
            bingoTowerOption,
            settingsOption,
        };

        command.SetAction((parseResult, cancellationToken) => new PatchRun(files, knownApks, patchSets, dataSources, timeProvider, parseResult.InvocationConfiguration.Output)
            .RunAsync(
                parseResult.GetValue(serverOption),
                parseResult.GetValue(apkOption),
                parseResult.GetValue(originalsOption),
                parseResult.GetValue(responseKeyOption),
                parseResult.GetValue(signingKeyOption),
                parseResult.GetValue(outputOption),
                parseResult.GetValue(bingoTowerOption),
                parseResult.GetRequiredValue(settingsOption),
                cancellationToken));

        return command;
    }

    private sealed class PatchRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownApk> knownApks,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        IReadOnlyDictionary<string, ServerDataSource> dataSources,
        TimeProvider timeProvider,
        TextWriter output)
    {
        private readonly CompatibilityWarnings _warnings = new(output);

        public async Task<int> RunAsync(
            string? server,
            string? apk,
            string? originals,
            string? responseKeyPath,
            string? signingKeyPath,
            string? outputPath,
            string? bingoTower,
            string settingsPath,
            CancellationToken cancellationToken)
        {
            return await _warnings.Run(exception => exception is InvalidDataException or CryptographicException).RunAsync(async () =>
            {
                var remembered = await ServerSettings.LoadAsync(files, settingsPath, cancellationToken);
                var folder = ServerFolder.Of(settingsPath);
                var address = server ?? remembered[ServerSettings.Address] ?? throw new OperatorException(
                    "Say where phones will reach the server with --server, or run start first, which remembers it.");
                if (bingoTower is not null && bingoTower is not ("1" or "2"))
                {
                    throw new OperatorException("--bingo-tower must be 1 or 2.");
                }

                var tower = bingoTower == "1" ? 1 : 2;
                var keyPath = responseKeyPath ?? folder.ResponseKey(remembered);
                var settings = new PatchSettings(ServerAddress.Parse(address), await ResponsePublicKeyAsync(keyPath, cancellationToken), tower);
                var original = await new ApkFinder(files, knownApks).FindAsync(apk ?? remembered[ServerSettings.Apk], originals ?? folder.Originals, cancellationToken);
                await _warnings.CheckAsync(original);
                using var signingKey = await SigningKeyAsync(signingKeyPath ?? folder.SigningKey, cancellationToken);
                var name = original.IsSupported ? original.Target.StandardFileName : original.Path;
                var destination = outputPath ?? Path.Combine(folder.Client, $"{Path.GetFileNameWithoutExtension(name)}{PatchedSuffix}");

                var patches = patchSets.TryGetValue(original.Target.Version, out var set)
                    ? set
                    : throw new OperatorException($"There are no patches for version {original.Target.Version}.");
                var source = tower == 1
                    ? dataSources.TryGetValue(original.Target.Version, out var found) ? found
                        : throw new OperatorException($"There is no master bundle source for version {original.Target.Version}.")
                    : null;

                await output.WriteLineAsync($"Patching {Path.GetFullPath(original.Path)} for {settings.Server.BaseUrl}");
                return await BuildAsync(original.Path, destination, patches, settings, signingKey, source, cancellationToken);
            });
        }

        private async Task<int> BuildAsync(
            string apkPath, string destination, ClientPatchSet patches, PatchSettings settings, ApkSigningKey signingKey,
            ServerDataSource? source, CancellationToken cancellationToken)
        {
            var partial = destination + ".partial";
            IReadOnlyList<string> errors;
            await using var original = files.OpenRead(apkPath);
            try
            {
                await using var patched = files.Create(partial);
                ApkPatcher.Patch(original, patched, patches, settings, signingKey, source);
                await output.WriteLineAsync("Checking the patched APK against the original");
                errors = ApkCheck.Compare(original, patched, patches, settings, signingKey, source);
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

            await output.WriteLineAsync(patches.ManifestFor(settings) is { } manifest
                ? $"  manifest  {manifest.Name}"
                : "  manifest  not changed: https:// needs no cleartext patch");
            await output.WriteLineAsync($"  boot      {BootConfig.BuildDateKey}");
            if (settings.BingoTower == 1)
            {
                await output.WriteLineAsync("  bingo     Tower 1 quests for Newbie sheets 5 and 6");
            }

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
                throw new OperatorException($"There is no response-signing key at {Path.GetFullPath(path)}. Make one with start or keygen.");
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
