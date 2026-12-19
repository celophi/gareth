using System.Reflection;

namespace Gareth.Api.Tests.Common;

internal sealed class EmptyListDefaultValueProvider : DefaultValueProvider
{
    private static readonly MethodInfo NonPublicGetDefaultValueMethod =
        typeof(DefaultValueProvider).GetMethod(nameof(GetDefaultValue), BindingFlags.Instance | BindingFlags.NonPublic)!;

    public static EmptyListDefaultValueProvider Instance { get; } = new();

    protected override object GetDefaultValue(Type type, Mock mock) =>
        type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)
            || type.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>))
            ? Array.CreateInstance(type.GetGenericArguments()[0], 0)
            : NonPublicGetDefaultValueMethod.Invoke(Empty, [type, mock])!;
}
