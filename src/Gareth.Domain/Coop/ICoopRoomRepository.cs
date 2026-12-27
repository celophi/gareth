using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Coop;

public interface ICoopRoomRepository
{
    Task<bool> AddAsync(CoopRoom room);

    Task<CoopRoom?> FindAsync(string id);

    Task<CoopRoom?> FindByNumberAsync(int number);

    Task<IReadOnlyList<CoopRoom>> ListOpenAsync(long? masterQuestChapterId, DateTimeOffset checkedInSince);

    Task<bool> TrySaveAsync(CoopRoom room);

    Task CloseHostedByAsync(AccountNumber host);

    Task DeleteCheckedInBeforeAsync(DateTimeOffset checkedInBefore);
}
