namespace Gareth.Domain.Providers;

public interface IReceivedRequestProvider
{
    Task<bool> TryAddAsync(string contentHash, DateTimeOffset forgetAt);
}
