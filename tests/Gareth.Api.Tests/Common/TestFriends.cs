using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

internal static class TestFriends
{
    public const long Riesz = 2;
    public const long Duran = 3;
    public const long Angela = 4;
    public const long Hawk = 5;
    public const long Lise = 6;
    public const long Kevin = 7;

    public const string FriendshipId = "f-riesz";
    public const string ReceivedId = "a-duran";
    public const string SentId = "a-angela";

    public static long UserIdOf(long number) => 1_000_000 + number;

    public static List<PlayerDataModel> Players() =>
    [
        Player(Defaults.AccountNumber, "Quilta", 4, seenDaysAgo: 0),
        Player(Riesz, "Riesz", 5, seenDaysAgo: 1),
        Player(Duran, "Duran", 40, seenDaysAgo: 2),
        Player(Angela, "Angela", 3, seenDaysAgo: 3),
        Player(Hawk, "Hawk", 2, seenDaysAgo: 5),
        Player(Lise, "Lise", 10, seenDaysAgo: 4),
    ];

    public static List<FriendshipDataModel> Friendships() =>
    [
        Friendship(FriendshipId, Defaults.AccountNumber, Riesz, isApproved: true),
        Friendship(ReceivedId, Duran, Defaults.AccountNumber, isApproved: false),
        Friendship(SentId, Defaults.AccountNumber, Angela, isApproved: false),
    ];

    public static PlayerDataModel Player(long number, string name, int rank, int seenDaysAgo) => new()
    {
        Number = number,
        Name = name,
        RankLevel = rank,
        RankExp = rank * 100,
        FavoriteMasterCharacterId = 600100000000 + number,
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
        MissionsSeenAt = Defaults.UtcNow.AddDays(-seenDaysAgo).ToUnixTimeSeconds(),
    };

    public static FriendshipDataModel Friendship(string id, long applicant, long target, bool isApproved) => new()
    {
        Id = id,
        Pair = $"{Math.Min(applicant, target)}:{Math.Max(applicant, target)}",
        Applicant = applicant,
        Target = target,
        AppliedAt = Defaults.RegisteredAtUnixSeconds,
        ApprovedAt = isApproved ? Defaults.RegisteredAtUnixSeconds + 60 : null,
    };

    public static void SetUpFriends(
        this Mock<IGameDatabaseProvider> mock, Func<List<PlayerDataModel>> players, Func<List<FriendshipDataModel>> friendships)
    {
        mock.Setup(a => a.GetPlayerByNumberAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => players().FirstOrDefault(player => player.Number == number));
        mock.Setup(a => a.ListPlayerCardsAsync(It.IsAny<IReadOnlyCollection<long>>()))
            .ReturnsAsync((IReadOnlyCollection<long> numbers) => [.. players().Where(player => numbers.Contains(player.Number)).OrderBy(player => player.Number)]);
        mock.Setup(a => a.ListSuggestedPlayerCardsAsync(It.IsAny<IReadOnlyCollection<long>>(), It.IsAny<int?>(), It.IsAny<int>()))
            .ReturnsAsync((IReadOnlyCollection<long> excluded, int? _, int limit) =>
                [.. players().Where(player => !excluded.Contains(player.Number)).OrderBy(player => player.Number).Take(limit)]);
        mock.Setup(a => a.ListFriendHelpersAsync(It.IsAny<IReadOnlyCollection<long>>()))
            .ReturnsAsync((IReadOnlyCollection<long> numbers) => [.. players().Where(player => numbers.Contains(player.Number)).OrderBy(player => player.Number)]);
        mock.Setup(a => a.GetHelperUsesAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => players().FirstOrDefault(player => player.Number == number));
        mock.Setup(a => a.ListFriendshipsAsync(It.IsAny<long>()))
            .ReturnsAsync((long number) => [.. friendships().Where(friendship => friendship.Applicant == number || friendship.Target == number)]);
    }
}
