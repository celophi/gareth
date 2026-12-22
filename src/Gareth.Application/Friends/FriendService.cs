using Gareth.Application.Players;
using Gareth.Domain.Friends;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Friends;

internal class FriendService(
    IFriendshipRepository friendshipRepository,
    IPlayerRepository playerRepository,
    IPlayerChanges playerChanges,
    IMasterDataProvider masterDataProvider,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : IFriendService
{
    public const int SuggestionCount = 10;

    public async Task<IReadOnlyList<PlayerCard>> GetFriendsAsync(UserId userId)
    {
        var friends = await ListOfAsync(userId.AccountNumber);
        await CountFriendsAsync(userId, friends);

        return await CardsOfAsync(friends.FriendNumbers);
    }

    public async Task<IReadOnlyList<FriendApplication>> GetReceivedAsync(UserId userId) =>
        await ApplicationsOfAsync((await ListOfAsync(userId.AccountNumber)).Received, friendship => friendship.Applicant);

    public async Task<IReadOnlyList<FriendApplication>> GetSentAsync(UserId userId) =>
        await ApplicationsOfAsync((await ListOfAsync(userId.AccountNumber)).Sent, friendship => friendship.Target);

    public async Task<int> CountReceivedAsync(UserId userId) => (await ListOfAsync(userId.AccountNumber)).Received.Count;

    public async Task<IReadOnlyList<PlayerCard>> NearRankAsync(UserId userId)
    {
        var (own, strangers) = await StrangersOfAsync(userId);
        var rank = own?.Rank.Level ?? 1;

        return [.. strangers
            .OrderBy(card => Math.Abs(card.Rank.Level - rank))
            .ThenByDescending(card => card.LastSeenAt)
            .Take(SuggestionCount)];
    }

    public async Task<IReadOnlyList<PlayerCard>> RecommendAsync(UserId userId)
    {
        var (_, strangers) = await StrangersOfAsync(userId);

        return [.. strangers.OrderByDescending(card => card.LastSeenAt).Take(SuggestionCount)];
    }

    public async Task<PlayerCard> SearchAsync(UserId userId, long targetUserId)
    {
        var target = OtherPlayer(userId, targetUserId);

        var cards = await playerRepository.GetCardsAsync([target]);

        return cards.Count > 0 ? cards[0] : throw NotFound(targetUserId);
    }

    public async Task<IReadOnlyList<MissionProgress>> ApplyAsync(UserId userId, long targetUserId)
    {
        var target = OtherPlayer(userId, targetUserId);
        var cards = await CardsByNumberAsync([userId.AccountNumber, target]);
        if (!cards.TryGetValue(target, out var targetCard))
        {
            throw NotFound(targetUserId);
        }

        var friends = await ListOfAsync(userId.AccountNumber);
        var friendship = friends.Apply(
            await ListOfAsync(target),
            LimitsOf(cards.GetValueOrDefault(userId.AccountNumber)),
            LimitsOf(targetCard),
            guidProvider.NewGuid().ToString("N"),
            timeProvider.GetUtcNow());
        if (!await friendshipRepository.AddAsync(friendship))
        {
            throw new GameException(
                GameErrorType.FriendApplicationDuplicated, $"An application between players {userId.AccountNumber.Value} and {target.Value} was made at the same time.");
        }

        return await CountFriendsAsync(userId, friends);
    }

    public async Task<IReadOnlyList<MissionProgress>> ApproveAsync(UserId userId, string applicationId)
    {
        var friends = await ListOfAsync(userId.AccountNumber);
        var applicant = friends.ApplicantOf(applicationId);
        var cards = await CardsByNumberAsync([userId.AccountNumber, applicant]);
        var approved = friends.Approve(
            applicationId,
            await ListOfAsync(applicant),
            LimitsOf(cards.GetValueOrDefault(userId.AccountNumber)),
            LimitsOf(cards.GetValueOrDefault(applicant)),
            timeProvider.GetUtcNow());
        if (!await friendshipRepository.ApproveAsync(approved))
        {
            throw ApplicationGone(applicationId);
        }

        return await CountFriendsAsync(userId, friends);
    }

    public async Task DenyAsync(UserId userId, string applicationId) =>
        await DeleteAsync((await ListOfAsync(userId.AccountNumber)).Deny(applicationId));

    public async Task CancelAsync(UserId userId, string applicationId) =>
        await DeleteAsync((await ListOfAsync(userId.AccountNumber)).Cancel(applicationId));

    public async Task<IReadOnlyList<MissionProgress>> RemoveAsync(UserId userId, long targetUserId)
    {
        var friend = UserId.From(targetUserId)?.AccountNumber ?? throw NotFound(targetUserId);
        var friends = await ListOfAsync(userId.AccountNumber);
        await DeleteAsync(friends.Unfriend(friend));

        return await CountFriendsAsync(userId, friends);
    }

    public async Task<IReadOnlyList<FriendHelper>> GetHelpersAsync(UserId userId, int attribute)
    {
        var helpers = new List<FriendHelper>();
        var now = timeProvider.GetUtcNow();
        foreach (var number in (await ListOfAsync(userId.AccountNumber)).FriendNumbers)
        {
            if (await playerRepository.GetByNumberAsync(number) is { } friend)
            {
                helpers.Add(new FriendHelper(friend.UserId, friend.StatusAt(now, masterDataProvider), friend.SupporterFor(attribute)));
            }
        }

        return helpers;
    }

    private static AccountNumber OtherPlayer(UserId userId, long targetUserId) =>
        UserId.From(targetUserId) is { } target && target != userId ? target.AccountNumber : throw NotFound(targetUserId);

    private static GameException NotFound(long targetUserId) =>
        new(GameErrorType.FriendPlayerNotFound, $"No other player has user id {targetUserId}.");

    private static GameException ApplicationGone(string applicationId) =>
        new(GameErrorType.FriendApplicationNotFound, $"Friend application {applicationId} was answered or withdrawn at the same time.");

    private async Task DeleteAsync(Friendship friendship)
    {
        if (!await friendshipRepository.DeleteAsync(friendship))
        {
            throw ApplicationGone(friendship.Id);
        }
    }

    private async Task<FriendList> ListOfAsync(AccountNumber number) => new(number, await friendshipRepository.ListOfAsync(number));

    private async Task<IReadOnlyList<MissionProgress>> CountFriendsAsync(UserId userId, FriendList friends) =>
        (await playerChanges.ApplyAsync(userId, player => player.CountFriends(friends.Friends.Count), counted => counted.Missions.Count > 0)).Missions;

    private FriendLimits LimitsOf(PlayerCard? card) => new(
        masterDataProvider.MaxFriendCountOf(card?.Rank.Level ?? 1),
        (int)masterDataProvider.DefineValueOf(Defines.FriendMaxCount));

    private async Task<IReadOnlyList<PlayerCard>> CardsOfAsync(IReadOnlyList<AccountNumber> numbers) =>
        numbers.Count == 0 ? [] : await playerRepository.GetCardsAsync(numbers);

    private async Task<Dictionary<AccountNumber, PlayerCard>> CardsByNumberAsync(IReadOnlyList<AccountNumber> numbers) =>
        (await CardsOfAsync(numbers)).ToDictionary(card => card.Number);

    private async Task<IReadOnlyList<FriendApplication>> ApplicationsOfAsync(
        IReadOnlyList<Friendship> applications, Func<Friendship, AccountNumber> otherOf)
    {
        var cards = await CardsByNumberAsync([.. applications.Select(otherOf)]);

        return [.. applications
            .Where(application => cards.ContainsKey(otherOf(application)))
            .OrderByDescending(application => application.AppliedAt)
            .Select(application => new FriendApplication(application.Id, cards[otherOf(application)]))];
    }

    private async Task<(PlayerCard? Own, IReadOnlyList<PlayerCard> Strangers)> StrangersOfAsync(UserId userId)
    {
        var friends = await ListOfAsync(userId.AccountNumber);
        var cards = await playerRepository.ListCardsAsync();

        return (cards.FirstOrDefault(card => card.Number == userId.AccountNumber), [.. cards.Where(card => !friends.Knows(card.Number))]);
    }
}
