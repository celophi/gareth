using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.Random;

internal sealed class RandomProvider : IRandomProvider
{
    public int NextInt(int maxExclusive) => System.Random.Shared.Next(maxExclusive);
}
