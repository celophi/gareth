namespace Gareth.Domain.Providers;

public interface IRandomProvider
{
    int NextInt(int maxExclusive);
}
