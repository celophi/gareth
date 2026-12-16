namespace Gareth.Tools.Providers;

public sealed class ProgramNotFoundException(string program, Exception innerException)
    : Exception($"The program {program} was not found.", innerException)
{
    public string Program { get; } = program;
}
