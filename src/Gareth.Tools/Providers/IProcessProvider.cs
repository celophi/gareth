namespace Gareth.Tools.Providers;

public interface IProcessProvider
{
    Task<ProcessResult> RunAsync(string program, IReadOnlyList<string> arguments, TextWriter? liveOutput, CancellationToken cancellationToken);
}
