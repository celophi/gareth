using Gareth.Tools.Providers;

namespace Gareth.Tools.Commands;

public sealed class OperatorRun(TextWriter output)
{
    public Func<ProgramNotFoundException, string> DescribeMissing { get; init; } = exception => exception.Message;

    public Func<Exception, bool> IsExpected { get; init; } = _ => false;

    public Func<Exception, Task>? WriteFailureAsync { get; init; }

    public async Task<int> RunAsync(Func<Task<int>> runAsync)
    {
        try
        {
            return await runAsync();
        }
        catch (ProgramNotFoundException exception)
        {
            await output.WriteLineAsync(DescribeMissing(exception));
            return ExitCodes.Failed;
        }
        catch (Exception exception) when (exception is OperatorException || IsExpected(exception))
        {
            await (WriteFailureAsync?.Invoke(exception) ?? output.WriteLineAsync(exception.Message));
            return ExitCodes.Failed;
        }
    }
}
