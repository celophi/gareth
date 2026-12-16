namespace Gareth.Infrastructure.Providers.RequestLog;

internal class InMemoryRequestLogProvider(int capacity) : IRequestLogProvider
{
    private readonly LinkedList<RequestLogDataModel> _entries = new();
    private readonly Lock _lock = new();

    public Task AppendAsync(RequestLogDataModel entry)
    {
        lock (_lock)
        {
            _entries.AddFirst(entry);

            while (_entries.Count > capacity)
            {
                _entries.RemoveLast();
            }
        }

        return Task.CompletedTask;
    }

    public Task<List<RequestLogDataModel>> ListNewestFirstAsync(int count)
    {
        lock (_lock)
        {
            return Task.FromResult(_entries.Take(count).ToList());
        }
    }
}
