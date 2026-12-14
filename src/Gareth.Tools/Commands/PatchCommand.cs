using System.CommandLine;
using System.Security.Cryptography;
using Gareth.Tools.Android;
using Gareth.Tools.Keys;
using Gareth.Tools.Originals;
using Gareth.Tools.Patching;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class PatchCommand
{
    public const string DefaultSigningKeyPath = "data/client/apk-signing.pem";
    public const string DefaultOutputDirectory = "data/client";

    public static Command Create(
        IFileSystemProvider files,
        IReadOnlyList<KnownOriginal> knownOriginals,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        TimeProvider timeProvider)
    {
        var serverOption = new Option<string>("--server")
        {
            Description = "The address players' clients reach the server at, such as http://203.0.113.7:8899. At most 34 characters.",
            Required = true,
        };
        var apkOption = new Option<string?>("--apk")
        {
            Description = "The original APK. By default, the supported APK in --originals.",
        };
        var originalsOption = new Option<string>("--originals")
        {
            Description = "The folder to look for the original APK in.",
            DefaultValueFactory = _ => VerifyCommand.DefaultDirectory,
        };
        var responseKeyOption = new Option<string>("--response-key")
        {
            Description = "The server's response-signing private key, made by keygen.",
            DefaultValueFactory = _ => KeygenCommand.DefaultPath,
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

        var command = new Command("patch", "Build the client APK for your server from the original.")
        {
            serverOption,
            apkOption,
            originalsOption,
            responseKeyOption,
            signingKeyOption,
            outputOption,
        };

        command.SetAction((parseResult, cancellationToken) => new PatchRun(files, knownOriginals, patchSets, timeProvider, parseResult.InvocationConfiguration.Output)
            .RunAsync(
                parseResult.GetRequiredValue(serverOption),
                parseResult.GetValue(apkOption),
                parseResult.GetRequiredValue(originalsOption),
                parseResult.GetRequiredValue(responseKeyOption),
                parseResult.GetRequiredValue(signingKeyOption),
                parseResult.GetValue(outputOption),
                cancellationToken));

        return command;
    }

    private sealed class PatchRun(
        IFileSystemProvider files,
        IReadOnlyList<KnownOriginal> knownOriginals,
        IReadOnlyDictionary<string, ClientPatchSet> patchSets,
        TimeProvider timeProvider,
        TextWriter output)
    {
        public async Task<int> RunAsync(
            string server, string? apk, string originals, string responseKeyPath, string signingKeyPath, string? outputPath, CancellationToken cancellationToken)
        {
            try
            {
                var settings = new PatchSettings(ServerAddress.Parse(server), await ResponsePublicKeyAsync(responseKeyPath, cancellationToken));
                var (apkPath, original) = await FindApkAsync(apk, originals, cancellationToken);
                using var signingKey = await SigningKeyAsync(signingKeyPath, cancellationToken);
                var destination = outputPath ?? Path.Combine(DefaultOutputDirectory, original.StandardFileName.Replace(".apk", "_gareth.apk", StringComparison.Ordinal));

                var patches = patchSets.TryGetValue(original.Version, out var set)
                    ? set
                    : throw new PatchException($"There are no patches for version {original.Version}.");

                await output.WriteLineAsync($"Patching {Path.GetFullPath(apkPath)} ({original.Version}) for {settings.Server.BaseUrl}");
                return await BuildAsync(apkPath, destination, patches, settings, signingKey, cancellationToken);
            }
            catch (Exception exception) when (exception is PatchException or InvalidDataException or CryptographicException)
            {
                await output.WriteLineAsync(exception.Message);
                return ExitCodes.Failed;
            }
        }

        private async Task<int> BuildAsync(
            string apkPath, string destination, ClientPatchSet patches, PatchSettings settings, ApkSigningKey signingKey, CancellationToken cancellationToken)
        {
            var partial = destination + ".partial";
            IReadOnlyList<string> errors;
            await using (var original = files.OpenRead(apkPath))
            await using (var patched = files.Create(partial))
            {
                ApkPatcher.Patch(original, patched, patches, settings, signingKey);
                await output.WriteLineAsync("Checking the patched APK against the original");
                errors = ApkCheck.Compare(original, patched, patches, settings, signingKey);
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
                throw new PatchException($"There is no response-signing key at {Path.GetFullPath(path)}. Make one with keygen.");
            }

            return ResponseSigningKey.PublicKeyOf(await files.ReadAllTextAsync(path, cancellationToken));
        }

        private async Task<(string Path, KnownOriginal Original)> FindApkAsync(string? apk, string originals, CancellationToken cancellationToken)
        {
            var verifier = new OriginalsVerifier(files, knownOriginals);
            if (apk is not null)
            {
                if (!files.FileExists(apk))
                {
                    throw new PatchException($"There is no file {Path.GetFullPath(apk)}.");
                }

                return await verifier.IdentifyAsync(apk, cancellationToken) is { Kind: OriginalKind.Apk } known
                    ? (apk, known)
                    : throw new PatchException($"{Path.GetFullPath(apk)} is not a supported APK. Run verify to see the supported versions.");
            }

            if (files.DirectoryExists(originals))
            {
                foreach (var path in files.FilesIn(originals))
                {
                    if (await verifier.IdentifyAsync(path, cancellationToken) is { Kind: OriginalKind.Apk } known)
                    {
                        return (path, known);
                    }
                }
            }

            throw new PatchException($"There is no supported APK in {Path.GetFullPath(originals)}. Run verify to see the supported versions.");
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
