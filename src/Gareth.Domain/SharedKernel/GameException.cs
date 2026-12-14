namespace Gareth.Domain.SharedKernel;

public class GameException(GameErrorType errorType, string? details = null)
    : Exception(errorType.GetDescription())
{
    public GameErrorType ErrorType { get; } = errorType;

    public string? Details { get; } = details;
}
