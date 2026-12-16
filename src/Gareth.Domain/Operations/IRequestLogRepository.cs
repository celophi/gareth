namespace Gareth.Domain.Operations;

public interface IRequestLogRepository
{
    Task AddAsync(RequestRecord record);

    Task<IReadOnlyList<RequestRecord>> ListRecentAsync(int count);
}
