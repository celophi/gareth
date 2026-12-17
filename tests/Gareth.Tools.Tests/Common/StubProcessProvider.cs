using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Common;

public sealed class StubProcessProvider(Func<string, ProcessResult> respond, Func<string, byte[]>? send = null) : IProcessProvider
{
    public List<string> Commands { get; } = [];

    public Task<ProcessResult> RunAsync(string program, IReadOnlyList<string> arguments, TextWriter? liveOutput, CancellationToken cancellationToken) =>
        Task.FromResult(Respond(program, arguments));

    public async Task<ProcessResult> StreamAsync(
        string program, IReadOnlyList<string> arguments, Func<Stream, CancellationToken, Task> readAsync, CancellationToken cancellationToken)
    {
        var result = Respond(program, arguments);
        using var stream = new MemoryStream(send?.Invoke(Commands[^1]) ?? []);
        await readAsync(stream, cancellationToken);
        return result;
    }

    private ProcessResult Respond(string program, IReadOnlyList<string> arguments)
    {
        var command = $"{program} {string.Join(' ', arguments)}";
        Commands.Add(command);
        return respond(command);
    }
}
