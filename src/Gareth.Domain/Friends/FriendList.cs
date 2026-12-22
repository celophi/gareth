using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Friends;

public sealed class FriendList(AccountNumber owner, IEnumerable<Friendship> friendships)
{
    private readonly List<Friendship> _friendships = [.. friendships.Where(friendship => friendship.Involves(owner))];

    public AccountNumber Owner { get; } = owner;

    public IReadOnlyList<Friendship> Friends => [.. _friendships.Where(friendship => !friendship.IsPending)];

    public IReadOnlyList<Friendship> Received => [.. _friendships.Where(friendship => friendship.IsPending && friendship.Target == Owner)];

    public IReadOnlyList<Friendship> Sent => [.. _friendships.Where(friendship => friendship.IsPending && friendship.Applicant == Owner)];

    public IReadOnlyList<AccountNumber> FriendNumbers => [.. Friends.Select(friendship => friendship.OtherThan(Owner))];

    public IReadOnlyList<AccountNumber> KnownNumbers => [Owner, .. _friendships.Select(friendship => friendship.OtherThan(Owner))];

    public bool Knows(AccountNumber number) => number == Owner || _friendships.Any(friendship => friendship.OtherThan(Owner) == number);

    public Friendship Apply(FriendList target, FriendLimits ownLimits, FriendLimits targetLimits, string id, DateTimeOffset now)
    {
        if (target.Owner == Owner)
        {
            throw new GameException(GameErrorType.FriendPlayerNotFound, "A player cannot apply to be their own friend.");
        }

        if (Knows(target.Owner))
        {
            throw new GameException(
                GameErrorType.FriendApplicationDuplicated,
                $"Players {Owner.Value} and {target.Owner.Value} are already friends or have an application pending.");
        }

        if (Friends.Count >= ownLimits.MaxFriends)
        {
            throw new GameException(GameErrorType.FriendListFull, $"Player {Owner.Value} already has {Friends.Count} friends, the most their rank allows.");
        }

        if (Sent.Count >= ownLimits.MaxApplications)
        {
            throw new GameException(GameErrorType.FriendApplicationsFull, $"Player {Owner.Value} already has {Sent.Count} applications waiting.");
        }

        if (target.Received.Count >= targetLimits.MaxApplications)
        {
            throw new GameException(
                GameErrorType.FriendTargetApplicationsFull, $"Player {target.Owner.Value} already has {target.Received.Count} applications to answer.");
        }

        if (target.Friends.Count >= targetLimits.MaxFriends)
        {
            throw new GameException(
                GameErrorType.FriendTargetListFull, $"Player {target.Owner.Value} already has {target.Friends.Count} friends, the most their rank allows.");
        }

        var friendship = Friendship.Apply(id, Owner, target.Owner, now);
        _friendships.Add(friendship);

        return friendship;
    }

    public AccountNumber ApplicantOf(string applicationId) => ReceivedApplication(applicationId).Applicant;

    public Friendship Approve(string applicationId, FriendList applicant, FriendLimits ownLimits, FriendLimits applicantLimits, DateTimeOffset now)
    {
        var application = ReceivedApplication(applicationId);
        if (Friends.Count >= ownLimits.MaxFriends)
        {
            throw new GameException(GameErrorType.FriendListFull, $"Player {Owner.Value} already has {Friends.Count} friends, the most their rank allows.");
        }

        if (applicant.Friends.Count >= applicantLimits.MaxFriends)
        {
            throw new GameException(
                GameErrorType.FriendTargetListFull, $"Player {applicant.Owner.Value} already has {applicant.Friends.Count} friends, the most their rank allows.");
        }

        var approved = application.Approve(now);
        _friendships[_friendships.IndexOf(application)] = approved;

        return approved;
    }

    public Friendship Deny(string applicationId) => Remove(ReceivedApplication(applicationId));

    public Friendship Cancel(string applicationId) => Remove(
        Sent.FirstOrDefault(friendship => friendship.Id == applicationId)
            ?? throw new GameException(GameErrorType.FriendApplicationNotFound, $"Player {Owner.Value} sent no application {applicationId} that is still waiting."));

    public Friendship Unfriend(AccountNumber friend) => Remove(
        Friends.FirstOrDefault(friendship => friendship.OtherThan(Owner) == friend)
            ?? throw new GameException(GameErrorType.FriendPlayerNotFound, $"Player {friend.Value} is not a friend of player {Owner.Value}."));

    private Friendship ReceivedApplication(string applicationId) =>
        Received.FirstOrDefault(friendship => friendship.Id == applicationId)
            ?? throw new GameException(GameErrorType.FriendApplicationNotFound, $"Player {Owner.Value} has no application {applicationId} waiting.");

    private Friendship Remove(Friendship friendship)
    {
        _friendships.Remove(friendship);

        return friendship;
    }
}
