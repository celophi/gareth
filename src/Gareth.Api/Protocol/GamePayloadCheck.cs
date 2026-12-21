using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace Gareth.Api.Protocol;

internal static class GamePayloadCheck
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<(PropertyInfo Property, bool ElementsRequired)>> Checked = new();

    public static bool HasNullElement(object? value)
    {
        if (value is null || !IsViewModel(value.GetType()))
        {
            return false;
        }

        foreach (var (property, elementsRequired) in Checked.GetOrAdd(value.GetType(), PropertiesOf))
        {
            var child = property.GetValue(value);
            if (child is IEnumerable elements and not string)
            {
                foreach (var element in elements)
                {
                    if ((element is null && elementsRequired) || HasNullElement(element))
                    {
                        return true;
                    }
                }
            }
            else if (HasNullElement(child))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsViewModel(Type type) =>
        type.Namespace?.StartsWith("Gareth.", StringComparison.Ordinal) == true && type is { IsClass: true };

    private static List<(PropertyInfo, bool)> PropertiesOf(Type type)
    {
        var nullability = new NullabilityInfoContext();
        return [.. type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0 && property.CanRead && !property.PropertyType.IsValueType)
            .Select(property => (property, ElementsRequired(nullability.Create(property))))];
    }

    private static bool ElementsRequired(NullabilityInfo info) =>
        info.ElementType?.ReadState == NullabilityState.NotNull
        || (info.GenericTypeArguments.Length == 1 && info.GenericTypeArguments[0].ReadState == NullabilityState.NotNull);
}
