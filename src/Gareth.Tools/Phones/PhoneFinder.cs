using Gareth.Tools.Originals;
using Gareth.Tools.Providers;

namespace Gareth.Tools.Phones;

public sealed class PhoneFinder(IProcessProvider processes, string adb)
{
    public static string DescribeMissing(ProgramNotFoundException exception) =>
        $"{exception.Program} was not found. Install Platform Tools from https://developer.android.com/tools/releases/platform-tools, or name the program with --adb.";

    public async Task<string> FindAsync(string? requested, CancellationToken cancellationToken)
    {
        var listing = await processes.RunAsync(adb, ["devices"], null, cancellationToken);
        var devices = listing.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split('\t'))
            .Where(columns => columns.Length == 2 && (requested is null || columns[0] == requested))
            .Select(columns => (Serial: columns[0], State: columns[1]))
            .ToList();

        return devices switch
        {
            [] when requested is not null => throw new OriginalNotFoundException($"The phone {requested} is not connected. Run {adb} devices to see which are."),
            [] => throw new OriginalNotFoundException("No phone is connected. Turn on USB debugging in its developer options, plug it in, and try again."),
            [(_, "unauthorized")] => throw new OriginalNotFoundException("The phone has not allowed this computer yet. Unlock it, accept the USB debugging question, and try again."),
            [(var serial, "device")] => serial,
            [var (serial, state)] => throw new OriginalNotFoundException($"The phone {serial} is not ready: {state}. Plug it in again, and try again."),
            _ => throw new OriginalNotFoundException($"Several phones are connected: {string.Join(", ", devices.Select(found => found.Serial))}. Choose one with --device."),
        };
    }
}
