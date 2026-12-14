using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Players;

public sealed class Player
{
    public const int StarterStamina = 50;
    public const int StarterPartyId = 1;

    private readonly List<long> _completedTutorialIds;

    private Player(AccountNumber number, PlayerProfile profile, IEnumerable<long> completedTutorialIds, DateTimeOffset registeredAt)
    {
        Number = number;
        Profile = profile;
        _completedTutorialIds = [.. completedTutorialIds];
        RegisteredAt = registeredAt;
    }

    public AccountNumber Number { get; }

    public UserId UserId => UserId.For(Number);

    public PlayerProfile Profile { get; }

    public IReadOnlyList<long> CompletedTutorialIds => _completedTutorialIds;

    public DateTimeOffset RegisteredAt { get; }

    public static Player Enroll(AccountNumber number, DateTimeOffset enrolledAt) =>
        new(number, PlayerProfile.Unnamed, [], enrolledAt);

    public static Player Reconstitute(
        AccountNumber number,
        PlayerProfile profile,
        IEnumerable<long> completedTutorialIds,
        DateTimeOffset registeredAt) =>
        new(number, profile, completedTutorialIds, registeredAt);

    public UserStatus StatusAt(DateTimeOffset now) => new(
        Profile,
        UserRank.Starting,
        Stamina.Full(StarterStamina, now),
        Stamina.Full(StarterStamina, now),
        StarterPartyId,
        StarterPartyId,
        RegisteredAt);

    public override bool Equals(object? obj) => obj is Player other && other.Number == Number;

    public override int GetHashCode() => Number.GetHashCode();
}
