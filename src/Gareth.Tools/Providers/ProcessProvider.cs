using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Gareth.Tools.Providers;

public sealed class ProcessProvider : IProcessProvider
{
    public async Task<ProcessResult> RunAsync(
        string program, IReadOnlyList<string> arguments, TextWriter? liveOutput, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, RedirectStandardError = true },
        };
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            throw new ProgramNotFoundException(program, exception);
        }

        var output = new StringBuilder();
        var gate = new Lock();
        await Task.WhenAll(ReadAsync(process.StandardOutput), ReadAsync(process.StandardError));
        await process.WaitForExitAsync(cancellationToken);

        return new ProcessResult(process.ExitCode, output.ToString());

        async Task ReadAsync(StreamReader reader)
        {
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                lock (gate)
                {
                    output.AppendLine(line);
                    liveOutput?.WriteLine(line);
                }
            }
        }
    }
}
