using Gareth.Application.Players;
using Gareth.Domain.Friends;
using Gareth.Domain.Missions;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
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

    public async Task<int> CheckInAsync(UserId userId)
    {
        var friends = await ListOfAsync(userId.AccountNumber);
        await CountFriendsAsync(userId, friends);

        return friends.Received.Count;
    }

    public async Task<IReadOnlyList<AccountNumber>> FriendsAmongAsync(UserId userId, IReadOnlyList<AccountNumber> numbers)
    {
        if (numbers.Count == 0)
        {
            return [];
        }

        var friends = (await ListOfAsync(userId.AccountNumber)).FriendNumbers;

        return [.. numbers.Where(friends.Contains)];
    }

    public async Task<IReadOnlyList<PlayerCard>> NearRankAsync(UserId userId)
    {
        var known = (await ListOfAsync(userId.AccountNumber)).KnownNumbers;
        var own = await playerRepository.GetCardsAsync([userId.AccountNumber]);

        return await playerRepository.ListCardsNearRankAsync(own.Count > 0 ? own[0].Rank.Level : 1, known, SuggestionCount);
    }

    public async Task<IReadOnlyList<PlayerCard>> RecommendAsync(UserId userId) =>
        [.. (await playerRepository.ListTopRankCardsAsync((await ListOfAsync(userId.AccountNumber)).KnownNumbers, SuggestionCount))
            .OrderByDescending(card => card.LastSeenAt)];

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

    public async Task<IReadOnlyList<FriendHelper>> GetHelpersAsync(UserId userId, int attribute) =>
        await HelpersAsync(userId, [.. (await ListOfAsync(userId.AccountNumber)).FriendNumbers.Select(friend => new QuestHelper(friend, attribute))]);

    public async Task<IReadOnlyList<FriendHelper>> HelpersOfAsync(UserId userId, IReadOnlyList<QuestHelper> helpers)
    {
        if (helpers.Count == 0)
        {
            return [];
        }

        var friends = (await ListOfAsync(userId.AccountNumber)).FriendNumbers;

        return await HelpersAsync(userId, [.. helpers.Where(helper => friends.Contains(helper.Friend))]);
    }

    private async Task<IReadOnlyList<FriendHelper>> HelpersAsync(UserId userId, IReadOnlyList<QuestHelper> helpers)
    {
        if (helpers.Count == 0)
        {
            return [];
        }

        var now = timeProvider.GetUtcNow();
        var mine = await playerRepository.GetHelperUseSheetAsync(userId.AccountNumber);
        var sheets = (await playerRepository.GetHelperSheetsAsync([.. helpers.Select(helper => helper.Friend)])).ToDictionary(sheet => sheet.Number);

        return [.. helpers
            .Where(helper => sheets.ContainsKey(helper.Friend))
            .Select(helper => new FriendHelper(
                sheets[helper.Friend].UserId,
                sheets[helper.Friend].StatusAt(now, masterDataProvider),
                sheets[helper.Friend].SupporterFor(helper.Attribute, masterDataProvider),
                mine?.UsesOf(helper.Friend, now) ?? 0))];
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

    private FriendLimits LimitsOf(PlayerCard? card) => new(masterDataProvider.MaxFriendCountOf(card?.Rank.Level ?? 1));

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
}
