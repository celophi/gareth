using Gareth.Domain.Providers;

namespace Gareth.Api.Tests.Common;

public sealed class InMemoryReceivedRequestProvider : IReceivedRequestProvider
{
    private readonly HashSet<string> _contentHashes = new(StringComparer.Ordinal);
    private readonly Lock _lock = new();

    public Task<bool> TryAddAsync(string contentHash, DateTimeOffset forgetAt)
    {
        lock (_lock)
        {
            return Task.FromResult(_contentHashes.Add(contentHash));
        }
    }
}
