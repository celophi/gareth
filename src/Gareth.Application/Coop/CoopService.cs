using Gareth.Application.Quests;
using Gareth.Application.Saving;
using Gareth.Domain.Coop;
using Gareth.Domain.Friends;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.Providers.MasterData;
using Gareth.Domain.Quests;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Coop;

internal class CoopService(
    ICoopRoomRepository roomRepository,
    IPlayerRepository playerRepository,
    IFriendshipRepository friendshipRepository,
    IQuestService questService,
    IMasterDataProvider masterDataProvider,
    IRandomProvider randomProvider,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : ICoopService
{
    public const int NumberTries = 10;

    public const int MostSaveTries = 10;

    public async Task<CoopRoom> OpenAsync(UserId userId, CoopRoomOpening opening, bool isCoopOn)
    {
        if (!isCoopOn)
        {
            throw new GameException(GameErrorType.CoopUnavailable, "Co-op is off: set Coop:PhotonAppId to turn it on.");
        }

        var chapter = masterDataProvider.GetQuestChapter(opening.MasterQuestChapterId);
        if (!chapter.CanMultiplay)
        {
            throw new GameException(GameErrorType.CoopUnavailable, $"Chapter {opening.MasterQuestChapterId} can't be played in co-op.");
        }

        if (string.IsNullOrWhiteSpace(opening.PhotonRoomName))
        {
            throw new GameException(GameErrorType.CoopUnavailable, "A co-op room needs the Photon room name the game chose.");
        }

        var host = (await PlayerOfAsync(userId)).CoopCard();
        var now = timeProvider.GetUtcNow();
        await roomRepository.DeleteCheckedInBeforeAsync(now - CoopRoom.KeptFor);
        await roomRepository.CloseHostedByAsync(userId.AccountNumber);

        for (var attempt = 0; attempt < NumberTries; attempt++)
        {
            var room = CoopRoom.Open(
                guidProvider.NewGuid().ToString("N"),
                CoopRoom.LowestNumber + randomProvider.NextInt(CoopRoom.NumberCount),
                opening,
                host,
                chapter.MultiPlayerCount,
                now);
            if (await roomRepository.AddAsync(room))
            {
                return room;
            }
        }

        throw new GameException(GameErrorType.CoopUnavailable, $"No free room number was found in {NumberTries} tries.");
    }

    public async Task<IReadOnlyList<CoopRoom>> ListAsync(UserId userId, long? masterQuestChapterId)
    {
        var now = timeProvider.GetUtcNow();
        var rooms = await roomRepository.ListOpenAsync(masterQuestChapterId, now - CoopRoom.QuietLimit);

        return [.. rooms.Where(room => room.IsListedFor(userId.AccountNumber, now))];
    }

    public Task<CoopRoom> JoinAsync(UserId userId, int number) =>
        ChangeAsync(
            $"Co-op room {number}",
            async () => await roomRepository.FindByNumberAsync(number)
                ?? throw new GameException(GameErrorType.CoopRoomNotFound, $"No co-op room has the number {number}."),
            async room =>
            {
                var player = await PlayerOfAsync(userId);

                return room.Admit(userId.AccountNumber, player.HasCleared(room.MasterQuestChapterId), timeProvider.GetUtcNow());
            });

    public Task<CoopRoom> UpdateAsync(UserId userId, string? roomId, CoopRoomChange change)
    {
        var id = roomId ?? throw new GameException(GameErrorType.CoopRoomGone, "The update names no co-op room.");

        return ChangeAsync(
            $"Co-op room {id}",
            () => RoomAsync(id),
            room => Task.FromResult(room.Change(userId.AccountNumber, change, timeProvider.GetUtcNow())));
    }

    public async Task<QuestStartOutcome> StartAsync(UserId userId, QuestStart start, bool chargesStamina)
    {
        var room = await RoomAsync(start.CoopRoomId);
        room.EnsurePlayable(userId.AccountNumber, start.MasterQuestChapterId);

        return await questService.StartAsync(userId, start with { Helpers = [] }, chargesStamina);
    }

    public async Task<CoopFinishOutcome> FinishAsync(UserId userId, QuestPlay play)
    {
        var (outcome, _) = await questService.FinishAsync(userId, play with { IsCoop = true });
        var room = outcome.CoopRoomId.Length > 0 ? await roomRepository.FindAsync(outcome.CoopRoomId) : null;

        return new CoopFinishOutcome(outcome, room is null ? [] : await MatesOfAsync(userId.AccountNumber, room));
    }

    private Task<CoopRoom> ChangeAsync(string what, Func<Task<CoopRoom>> load, Func<CoopRoom, Task<CoopRoom>> change) =>
        SaveTries.RepeatAsync(
            what,
            async () =>
            {
                var room = await load();
                var changed = await change(room);

                return (changed, changed == room || await roomRepository.TrySaveAsync(changed));
            },
            MostSaveTries);

    private async Task<IReadOnlyList<CoopMate>> MatesOfAsync(AccountNumber self, CoopRoom room)
    {
        var others = new[] { room.Host.Number }.Concat(room.Guests.Select(guest => guest.Number)).Where(number => number != self).ToList();
        if (others.Count == 0)
        {
            return [];
        }

        var cards = (await playerRepository.GetCardsAsync(others)).ToDictionary(card => card.Number);
        var friendships = new FriendList(self, await friendshipRepository.ListOfAsync(self));
        var leaders = new Dictionary<AccountNumber, CoopRoomHost> { [room.Host.Number] = room.Host };
        foreach (var number in others.Where(number => number != room.Host.Number))
        {
            if (await playerRepository.GetByNumberAsync(number) is { } guest)
            {
                leaders[number] = guest.CoopCard();
            }
        }

        return
        [
            .. others
                .Where(number => cards.ContainsKey(number) && leaders.ContainsKey(number))
                .Select(number => MateOf(cards[number], leaders[number], room, friendships)),
        ];
    }

    private static CoopMate MateOf(PlayerCard card, CoopRoomHost leader, CoopRoom room, FriendList friendships) => new(
        card,
        card.Number == room.Host.Number,
        room.Guests.FirstOrDefault(guest => guest.Number == card.Number)?.Seat ?? 0,
        leader.MasterCharacterId,
        leader.CharacterRarity,
        friendships.FriendNumbers.Contains(card.Number),
        friendships.Received.Concat(friendships.Sent).Any(friendship => friendship.Involves(card.Number)));

    private async Task<CoopRoom> RoomAsync(string roomId) =>
        (roomId.Length > 0 ? await roomRepository.FindAsync(roomId) : null)
            ?? throw new GameException(GameErrorType.CoopRoomGone, $"No co-op room has the id {roomId}.");

    private async Task<Player> PlayerOfAsync(UserId userId) =>
        await playerRepository.GetByNumberAsync(userId.AccountNumber) ?? throw new GameException(GameErrorType.PlayerNotFound);
}
