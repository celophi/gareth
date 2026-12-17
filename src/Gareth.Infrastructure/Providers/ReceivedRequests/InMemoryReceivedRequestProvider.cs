using Gareth.Domain.Providers;

namespace Gareth.Infrastructure.Providers.ReceivedRequests;

internal sealed class InMemoryReceivedRequestProvider : IReceivedRequestProvider
{
    private readonly HashSet<string> _contentHashes = new(StringComparer.Ordinal);
    private readonly PriorityQueue<string, DateTimeOffset> _oldestFirst = new();
    private readonly Lock _lock = new();

    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _contentHashes.Count;
            }
        }
    }

    public bool TryAdd(string contentHash, DateTimeOffset now, DateTimeOffset forgetAt)
    {
        lock (_lock)
        {
            while (_oldestFirst.TryPeek(out var oldest, out var oldestForgetAt) && oldestForgetAt < now)
            {
                _oldestFirst.Dequeue();
                _contentHashes.Remove(oldest);
            }

            if (!_contentHashes.Add(contentHash))
            {
                return false;
            }

            _oldestFirst.Enqueue(contentHash, forgetAt);
            return true;
        }
    }
}
