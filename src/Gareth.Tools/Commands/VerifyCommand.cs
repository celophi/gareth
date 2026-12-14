using System.CommandLine;
using Gareth.Tools.Originals;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public static class VerifyCommand
{
    public const string DefaultDirectory = "data/originals";

    public static Command Create(IFileSystemProvider files, IReadOnlyList<KnownOriginal> knownOriginals)
    {
        var directoryOption = new Option<string>("--originals")
        {
            Description = "The folder with your APK and device data backup.",
            DefaultValueFactory = _ => DefaultDirectory,
        };

        var command = new Command("verify", "Check that your APK and device data backup are a version Gareth supports.")
        {
            directoryOption,
        };

        command.SetAction((parseResult, cancellationToken) => RunAsync(
            files,
            knownOriginals,
            parseResult.GetRequiredValue(directoryOption),
            parseResult.InvocationConfiguration.Output,
            cancellationToken));

        return command;
    }

    private static async Task<int> RunAsync(
        IFileSystemProvider files,
        IReadOnlyList<KnownOriginal> knownOriginals,
        string directory,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        if (!files.DirectoryExists(directory))
        {
            await output.WriteLineAsync($"There is no folder {Path.GetFullPath(directory)}. Put your APK and device data backup there.");
            return ExitCodes.Failed;
        }

        await output.WriteLineAsync($"Checking the files in {Path.GetFullPath(directory)}");
        var check = await new OriginalsVerifier(files, knownOriginals).CheckAsync(directory, cancellationToken);

        foreach (var file in check.Files)
        {
            await output.WriteLineAsync(Describe(file));
        }

        var completeVersions = check.CompleteVersions;
        if (completeVersions.Count == 0)
        {
            await output.WriteLineAsync("Not found: an APK and a device data backup of the same supported version.");
            foreach (var original in knownOriginals)
            {
                await output.WriteLineAsync($"  {original.StandardFileName}  {original.Sha256}");
            }

            return ExitCodes.Failed;
        }

        await output.WriteLineAsync($"Found the APK and device data backup for {string.Join(", ", completeVersions)}.");
        return ExitCodes.Succeeded;
    }

    private static string Describe(CheckedFile file) => file.Match switch
    {
        null => $"  unknown      {file.FileName}",
        { } match when match.StandardFileName != file.FileName =>
            $"  {Label(match.Kind),-12} {file.FileName}: {match.Version}, usually named {match.StandardFileName}",
        { } match => $"  {Label(match.Kind),-12} {file.FileName}: {match.Version}",
    };

    private static string Label(OriginalKind kind) => kind switch
    {
        OriginalKind.Apk => "APK",
        _ => "device data",
    };
}
