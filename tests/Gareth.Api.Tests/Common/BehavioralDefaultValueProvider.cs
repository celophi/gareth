using System.Reflection;

namespace Gareth.Api.Tests.Common;

internal sealed class BehavioralDefaultValueProvider(DefaultValueProvider originalDefaultValueProvider) : DefaultValueProvider
{
    private static readonly MethodInfo NonPublicGetDefaultValueMethod =
        typeof(DefaultValueProvider).GetMethod(nameof(GetDefaultValue), BindingFlags.Instance | BindingFlags.NonPublic)!;

    private readonly Dictionary<Type, Func<object?>> _registrations = [];

    public void ClearAllRegistrations() => _registrations.Clear();

    public void RegisterDefault<T>(Func<T> valueFunction, bool allowReplacement = false)
    {
        if (_registrations.ContainsKey(typeof(T)) && !allowReplacement)
        {
            throw new InvalidOperationException(
                $"Cannot add default registration for type '{typeof(T).FullName}'. Registration already exists.");
        }

        _registrations[typeof(T)] = () => valueFunction();
    }

    protected override object GetDefaultValue(Type type, Mock mock) =>
        _registrations.TryGetValue(type, out var valueFunction)
            ? valueFunction()!
            : NonPublicGetDefaultValueMethod.Invoke(originalDefaultValueProvider, [type, mock])!;
}
