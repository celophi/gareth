using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Friends;

public interface IFriendService
{
    Task<IReadOnlyList<PlayerCard>> GetFriendsAsync(UserId userId);

    Task<IReadOnlyList<FriendApplication>> GetReceivedAsync(UserId userId);

    Task<IReadOnlyList<FriendApplication>> GetSentAsync(UserId userId);

    Task<int> CheckInAsync(UserId userId);

    Task<IReadOnlyList<AccountNumber>> FriendsAmongAsync(UserId userId, IReadOnlyList<AccountNumber> numbers);

    Task<IReadOnlyList<PlayerCard>> NearRankAsync(UserId userId);

    Task<IReadOnlyList<PlayerCard>> RecommendAsync(UserId userId);

    Task<PlayerCard> SearchAsync(UserId userId, long targetUserId);

    Task<IReadOnlyList<MissionProgress>> ApplyAsync(UserId userId, long targetUserId);

    Task<IReadOnlyList<MissionProgress>> ApproveAsync(UserId userId, string applicationId);

    Task DenyAsync(UserId userId, string applicationId);

    Task CancelAsync(UserId userId, string applicationId);

    Task<IReadOnlyList<MissionProgress>> RemoveAsync(UserId userId, long targetUserId);

    Task<IReadOnlyList<FriendHelper>> GetHelpersAsync(UserId userId, int attribute);

    Task<IReadOnlyList<FriendHelper>> HelpersOfAsync(UserId userId, IReadOnlyList<QuestHelper> helpers);
}
