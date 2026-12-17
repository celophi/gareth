namespace Gareth.Domain.Providers;

internal static class RandomProviderExtensions
{
    public static T Pick<T>(this IRandomProvider randomProvider, IReadOnlyList<T> candidates) =>
        candidates[randomProvider.NextInt(candidates.Count)];

    public static T? PickWeighted<T>(this IRandomProvider randomProvider, IReadOnlyList<T> candidates, Func<T, int> rateOf)
        where T : class
    {
        var roll = randomProvider.NextInt(Math.Max(1, candidates.Sum(rateOf)));

        foreach (var candidate in candidates)
        {
            if (roll < rateOf(candidate))
            {
                return candidate;
            }

            roll -= rateOf(candidate);
        }

        return candidates is [.., var last] ? last : null;
    }
}
