using Gareth.Domain.Operations;
using Gareth.Infrastructure.Providers.RequestLog;

namespace Gareth.Infrastructure.Repositories;

internal class RequestLogRepository(IRequestLogProvider requestLog) : IRequestLogRepository
{
    public Task AddAsync(RequestRecord record) => requestLog.AppendAsync(new RequestLogDataModel
    {
        At = record.At,
        Method = record.Method,
        Path = record.Path,
        StatusCode = record.StatusCode,
        Duration = record.Duration,
        PlayerId = record.PlayerId,
        Body = record.Body,
        ClientAddress = record.ClientAddress,
    });

    public async Task<IReadOnlyList<RequestRecord>> ListRecentAsync(int count) =>
        [.. (await requestLog.ListNewestFirstAsync(count)).Select(entry => new RequestRecord(
            entry.At,
            entry.Method,
            entry.Path,
            entry.StatusCode,
            entry.Duration,
            entry.PlayerId,
            entry.Body,
            entry.ClientAddress))];
}
