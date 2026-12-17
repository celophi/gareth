using System.Formats.Tar;
using System.Globalization;
using System.IO.Compression;
using Gareth.Tools.Originals;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Phones;

public sealed class InstalledGame(IFileSystemProvider files, IProcessProvider processes, TextWriter output, string adb, string serial)
{
    private const string DataParent = "/sdcard/Android/data";
    private const string PackagePrefix = "package:";
    private const int ProgressSteps = 10;

    private static readonly DateTimeOffset EarliestZipTime = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public async Task<IReadOnlyList<string>> FindApksAsync(CancellationToken cancellationToken)
    {
        var result = await ShellAsync($"pm path {KnownApks.Package}", cancellationToken);
        var paths = result.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.StartsWith(PackagePrefix, StringComparison.Ordinal))
            .Select(line => line[PackagePrefix.Length..])
            .ToList();

        return paths.Count > 0 ? paths : throw new PhoneCopyException($"The phone {serial} does not have the game.");
    }

    public async Task<long> CountDataFilesAsync(CancellationToken cancellationToken)
    {
        var result = await ShellAsync($"find {DataParent}/{KnownApks.Package} -type f 2>/dev/null | wc -l", cancellationToken);
        return ReadNumber(result) is var count and > 0
            ? count
            : throw new PhoneCopyException($"The phone {serial} has the game, but none of its downloaded data, so there is no complete game to back up.");
    }

    public async Task CopyApkAsync(string path, string destination, CancellationToken cancellationToken)
    {
        var expected = ReadNumber(await ShellAsync($"stat -c %s '{path}'", cancellationToken));
        long copied = 0;
        await StreamAsync(
            $"cat '{path}'",
            async (stream, token) =>
            {
                await using var file = files.Create(destination);
                await stream.CopyToAsync(file, token);
                copied = file.Length;
            },
            cancellationToken);

        if (copied != expected)
        {
            throw new PhoneCopyException($"Only {Format(copied)} of the APK's {Format(expected)} bytes arrived. Check the cable.");
        }
    }

    public async Task CopyDataAsync(string destination, long expected, CancellationToken cancellationToken)
    {
        long copied = 0;
        await StreamAsync(
            $"tar -c -C {DataParent} {KnownApks.Package} 2>/dev/null",
            async (stream, token) =>
            {
                await using var zip = await ZipArchive.CreateAsync(files.Create(destination), ZipArchiveMode.Create, leaveOpen: false, entryNameEncoding: null, token);
                await using var tar = new TarReader(stream, leaveOpen: true);
                while (await tar.GetNextEntryAsync(copyData: false, token) is { } entry)
                {
                    if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile))
                    {
                        continue;
                    }

                    await AddAsync(zip, entry, token);
                    copied++;
                    await ReportAsync(copied, expected);
                }

                await stream.CopyToAsync(Stream.Null, token);
            },
            cancellationToken);

        if (copied != expected)
        {
            throw new PhoneCopyException(
                $"The phone has {Format(expected)} files, but {Format(copied)} arrived. Check the cable, and close the game in case it was changing them.");
        }
    }

    private static async Task AddAsync(ZipArchive zip, TarEntry source, CancellationToken cancellationToken)
    {
        var entry = zip.CreateEntry(source.Name, CompressionLevel.NoCompression);
        entry.LastWriteTime = source.ModificationTime < EarliestZipTime ? EarliestZipTime : source.ModificationTime;
        if (source.DataStream is { } data)
        {
            await using var target = await entry.OpenAsync(cancellationToken);
            await data.CopyToAsync(target, cancellationToken);
        }
    }

    private static long ReadNumber(ProcessResult result) =>
        long.TryParse(result.Output.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0;

    private static string Format(long number) => number.ToString("N0", CultureInfo.InvariantCulture);

    private async Task ReportAsync(long copied, long expected)
    {
        if (copied * ProgressSteps / expected > (copied - 1) * ProgressSteps / expected)
        {
            await output.WriteLineAsync($"  {Format(copied)} of {Format(expected)} files");
        }
    }

    private Task<ProcessResult> ShellAsync(string command, CancellationToken cancellationToken) =>
        processes.RunAsync(adb, ["-s", serial, "shell", command], null, cancellationToken);

    private async Task StreamAsync(string command, Func<Stream, CancellationToken, Task> readAsync, CancellationToken cancellationToken)
    {
        try
        {
            var result = await processes.StreamAsync(adb, ["-s", serial, "exec-out", command], readAsync, cancellationToken);
            if (!result.Succeeded)
            {
                throw new PhoneCopyException($"The phone stopped sending: {result.Output.Trim()}");
            }
        }
        catch (EndOfStreamException)
        {
            throw new PhoneCopyException("The phone stopped sending in the middle of a file. Check the cable.");
        }
    }
}
