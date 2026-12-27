using System.Globalization;

namespace Gareth.Domain.SharedKernel;

internal static class RecordIds
{
    public static int HighestOf(IEnumerable<string> ids, string prefix) => ids.Select(id => NumberOf(id, prefix)).Append(0).Max();

    public static int NumberOf(string id, string prefix) =>
        id.StartsWith(prefix, StringComparison.Ordinal)
        && int.TryParse(id.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : 0;
}
