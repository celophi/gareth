using System.ComponentModel;
using System.Reflection;

namespace Gareth.Domain.SharedKernel;

public static class GameErrorTypeExtensions
{
    public static string GetDescription(this GameErrorType errorType) =>
        typeof(GameErrorType).GetField(errorType.ToString())?.GetCustomAttribute<DescriptionAttribute>()?.Description
        ?? errorType.ToString();
}
