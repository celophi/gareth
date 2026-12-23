using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Gareth.Tools.Providers;

public sealed class ProcessProvider : IProcessProvider
{
    private static readonly TimeSpan StopDeadline = TimeSpan.FromSeconds(10);

    public async Task<ProcessResult> RunAsync(
        string program, IReadOnlyList<string> arguments, TextWriter? liveOutput, CancellationToken cancellationToken)
    {
        using var process = Start(program, arguments);
        var output = new StringBuilder();
        var gate = new Lock();
        try
        {
            await Task.WhenAll(ReadAsync(process.StandardOutput), ReadAsync(process.StandardError));
            await process.WaitForExitAsync(cancellationToken);
            return new ProcessResult(process.ExitCode, output.ToString());
        }
        finally
        {
            Stop(process);
        }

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

    public async Task<ProcessResult> StreamAsync(
        string program, IReadOnlyList<string> arguments, Func<Stream, CancellationToken, Task> readAsync, CancellationToken cancellationToken)
    {
        using var process = Start(program, arguments);
        try
        {
            var errors = process.StandardError.ReadToEndAsync(cancellationToken);
            await readAsync(process.StandardOutput.BaseStream, cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return new ProcessResult(process.ExitCode, await errors);
        }
        finally
        {
            Stop(process);
        }
    }

    private static void Stop(Process process)
    {
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit(StopDeadline);
        }
    }

    private static Process Start(string program, IReadOnlyList<string> arguments)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo(program, arguments) { RedirectStandardOutput = true, RedirectStandardError = true },
        };
        try
        {
            process.Start();
            return process;
        }
        catch (Win32Exception exception)
        {
            process.Dispose();
            throw new ProgramNotFoundException(program, exception);
        }
    }
}
