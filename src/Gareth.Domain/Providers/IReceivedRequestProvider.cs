namespace Gareth.Domain.Providers;

public interface IReceivedRequestProvider
{
    bool TryAdd(string contentHash, DateTimeOffset now, DateTimeOffset forgetAt);
}
