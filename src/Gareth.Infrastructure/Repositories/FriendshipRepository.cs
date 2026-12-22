using Gareth.Domain.Friends;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class FriendshipRepository(IGameDatabaseProvider database) : IFriendshipRepository
{
    public async Task<IReadOnlyList<Friendship>> ListOfAsync(AccountNumber number) =>
        [.. (await database.ListFriendshipsAsync(number.Value)).Select(Unmap)];

    public Task<bool> AddAsync(Friendship friendship) => database.InsertFriendshipAsync(new FriendshipDataModel
    {
        Id = friendship.Id,
        Pair = PairOf(friendship.Applicant, friendship.Target),
        Applicant = friendship.Applicant.Value,
        Target = friendship.Target.Value,
        AppliedAt = friendship.AppliedAt.ToUnixTimeSeconds(),
        ApprovedAt = friendship.ApprovedAt?.ToUnixTimeSeconds(),
    });

    public Task<bool> ApproveAsync(Friendship friendship) =>
        database.ApproveFriendshipAsync(friendship.Id, (friendship.ApprovedAt ?? throw new ArgumentException("The friendship is not approved.", nameof(friendship))).ToUnixTimeSeconds());

    public Task<bool> DeleteAsync(Friendship friendship) => database.DeleteFriendshipAsync(friendship.Id);

    public Task DeleteAllOfAsync(AccountNumber number) => database.DeleteFriendshipsOfAsync(number.Value);

    private static string PairOf(AccountNumber first, AccountNumber second) =>
        $"{Math.Min(first.Value, second.Value)}:{Math.Max(first.Value, second.Value)}";

    private static Friendship Unmap(FriendshipDataModel data) => new(
        data.Id,
        AccountNumber.From(data.Applicant),
        AccountNumber.From(data.Target),
        DateTimeOffset.FromUnixTimeSeconds(data.AppliedAt),
        data.ApprovedAt is { } approvedAt ? DateTimeOffset.FromUnixTimeSeconds(approvedAt) : null);
}
