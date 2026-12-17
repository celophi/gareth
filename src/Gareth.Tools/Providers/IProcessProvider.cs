namespace Gareth.Tools.Providers;

public interface IProcessProvider
{
    Task<ProcessResult> RunAsync(string program, IReadOnlyList<string> arguments, TextWriter? liveOutput, CancellationToken cancellationToken);

    Task<ProcessResult> StreamAsync(
        string program, IReadOnlyList<string> arguments, Func<Stream, CancellationToken, Task> readAsync, CancellationToken cancellationToken);
}
