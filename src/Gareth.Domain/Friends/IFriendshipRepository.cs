using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Friends;

public interface IFriendshipRepository
{
    Task<IReadOnlyList<Friendship>> ListOfAsync(AccountNumber number);

    Task<bool> AddAsync(Friendship friendship);

    Task<bool> ApproveAsync(Friendship friendship);

    Task<bool> DeleteAsync(Friendship friendship);

    Task DeleteAllOfAsync(AccountNumber number);
}
