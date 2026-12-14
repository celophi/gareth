namespace Gareth.Domain.Operations;

public interface IRequestLogService
{
    Task RecordAsync(RequestRecord record);

    Task<IReadOnlyList<RequestRecord>> ListRecentAsync(int count);
}
