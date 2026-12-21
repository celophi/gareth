using Gareth.Tools.Originals;
using Gareth.Tools.Preparing;

namespace Gareth.Tools.Commands;

public sealed class CompatibilityWarnings(TextWriter output)
{
    private const string CarryingOn = "         Carrying on anyway. This is not supported: it may fail, or the game may not work.";

    public bool Any { get; private set; }

    public async Task CheckAsync(SelectedApk apk)
    {
        if (!apk.IsSupported)
        {
            await WarnAsync($"{Path.GetFileName(apk.Path)} is not the APK Gareth is built for, the Google Play release of {apk.Target.Version}.", CarryingOn);
        }
    }

    public async Task CheckAsync(DeviceDataBackup backup, string version)
    {
        if (!backup.IsExpected)
        {
            await WarnAsync($"The device data backup is not the data Gareth is built for, which is the last update of {version} in English.", CarryingOn);
        }
    }

    public async Task CheckAsync(DeviceDataCheck check)
    {
        if (!check.IsComplete)
        {
            await WarnAsync(
                $"The device data backup is not complete. It has {check.Describe()}.",
                "         Carrying on without them. The game stops or shows errors when it needs one of them.");
        }
    }

    public OperatorRun Run(Func<Exception, bool> isExpected) => new(output)
    {
        IsExpected = exception => isExpected(exception) || (Any && exception is not OperationCanceledException),
        WriteFailureAsync = WriteFailureAsync,
    };

    public async Task WriteFailureAsync(Exception exception)
    {
        await output.WriteLineAsync(exception.Message);
        if (Any)
        {
            await output.WriteLineAsync("The warning above is the likely reason.");
        }
    }

    private async Task WarnAsync(string problem, string consequence)
    {
        Any = true;
        await output.WriteLineAsync($"WARNING: {problem}");
        await output.WriteLineAsync(consequence);
    }
}
