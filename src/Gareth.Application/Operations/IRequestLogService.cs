using Gareth.Domain.Operations;

namespace Gareth.Application.Operations;

public interface IRequestLogService
{
    Task RecordAsync(RequestRecord record);

    Task<IReadOnlyList<RequestRecord>> ListRecentAsync(int count);
}
