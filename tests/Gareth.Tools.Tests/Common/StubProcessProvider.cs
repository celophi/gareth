using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Common;

public sealed class StubProcessProvider(Func<string, ProcessResult> respond) : IProcessProvider
{
    public List<string> Commands { get; } = [];

    public Task<ProcessResult> RunAsync(string program, IReadOnlyList<string> arguments, TextWriter? liveOutput, CancellationToken cancellationToken)
    {
        var command = $"{program} {string.Join(' ', arguments)}";
        Commands.Add(command);
        return Task.FromResult(respond(command));
    }
}
