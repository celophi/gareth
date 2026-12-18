using Gareth.Domain.Operations;

namespace Gareth.Application.Operations;

internal class RequestLogService(IRequestLogRepository requestLogRepository) : IRequestLogService
{
    public const int MaximumCount = 500;

    public Task RecordAsync(RequestRecord record) => requestLogRepository.AddAsync(record);

    public Task<IReadOnlyList<RequestRecord>> ListRecentAsync(int count) =>
        requestLogRepository.ListRecentAsync(Math.Clamp(count, 1, MaximumCount));
}
