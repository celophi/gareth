using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Coop;

public sealed record CoopRoom(
    string Id,
    int Number,
    long MasterQuestChapterId,
    CoopRoomStatus Status,
    CoopRoomSettings Settings,
    CoopRoomHost Host,
    IReadOnlyList<CoopRoomGuest> Guests,
    IReadOnlyList<AccountNumber> Kicked,
    int MaxUserCount,
    string PhotonRoomName,
    string StartHostUser,
    string ApplicationVersion,
    string AssetHash,
    DateTimeOffset OpenedAt,
    DateTimeOffset? PlayedAt,
    DateTimeOffset CheckedInAt,
    long Version)
{
    public const int LowestNumber = 10_000_000;

    public const int NumberCount = 90_000_000;

    public static TimeSpan QuietLimit { get; } = TimeSpan.FromMinutes(1);

    public static TimeSpan KeptFor { get; } = TimeSpan.FromDays(1);

    public bool IsFull => Guests.Count >= MaxUserCount - 1;

    public static CoopRoom Open(string id, int number, CoopRoomOpening opening, CoopRoomHost host, int maxUserCount, DateTimeOffset now) => new(
        id,
        number,
        opening.MasterQuestChapterId,
        CoopRoomStatus.Open,
        opening.Settings.Tidied(),
        host,
        [],
        [],
        maxUserCount,
        opening.PhotonRoomName,
        string.Empty,
        opening.ApplicationVersion,
        opening.AssetHash,
        now,
        null,
        now,
        0);

    public bool IsAliveAt(DateTimeOffset now) => Status is CoopRoomStatus.Open or CoopRoomStatus.Play && now - CheckedInAt <= QuietLimit;

    public bool IsListedFor(AccountNumber player, DateTimeOffset now) =>
        Status == CoopRoomStatus.Open
        && IsAliveAt(now)
        && !Settings.NeedsNumber
        && !IsFull
        && !Kicked.Contains(player)
        && Host.Number != player;

    public CoopRoom Admit(AccountNumber player, bool hasCleared, DateTimeOffset now)
    {
        if (!IsAliveAt(now))
        {
            throw new GameException(GameErrorType.CoopRoomNotFound, $"Co-op room {Number} is closed or its host has gone quiet.");
        }

        if (Host.Number == player)
        {
            return this;
        }

        var returning = Guests.FirstOrDefault(guest => guest.Number == player);
        if (returning is not null)
        {
            return this with { Guests = [.. Guests.Where(guest => guest != returning), returning] };
        }

        if (Kicked.Contains(player))
        {
            throw new GameException(GameErrorType.CoopRoomKicked, $"The host removed player {player.Value} from co-op room {Number}.");
        }

        if (Status != CoopRoomStatus.Open)
        {
            throw new GameException(GameErrorType.CoopRoomNotOpen, $"Co-op room {Number} has started its battle.");
        }

        if (IsFull)
        {
            throw new GameException(GameErrorType.CoopRoomFull, $"Co-op room {Number} has {MaxUserCount} players already.");
        }

        if (Settings.IsCleared && !hasCleared)
        {
            throw new GameException(
                GameErrorType.CoopRoomNeedsClear,
                $"Co-op room {Number} is for players who have cleared chapter {MasterQuestChapterId}.");
        }

        var seat = Enumerable.Range(1, MaxUserCount).First(seat => Guests.All(guest => guest.Seat != seat));

        return this with { Guests = [.. Guests, new CoopRoomGuest(player, seat)] };
    }

    public CoopRoom Change(AccountNumber by, CoopRoomChange change, DateTimeOffset now)
    {
        var host = by == Host.Number || TakesOver(by, change) ? by
            : throw new GameException(GameErrorType.CoopRoomNotHost, $"Player {by.Value} is not the host of co-op room {Number}.");

        if (Status == CoopRoomStatus.Close)
        {
            return this;
        }

        var status = change.Status is CoopRoomStatus.Open or CoopRoomStatus.Play or CoopRoomStatus.Close ? change.Status : Status;

        return this with
        {
            Status = status,
            Settings = change.Settings.Tidied(),
            Host = change.Host with { Number = host },
            Guests = [.. change.Guests.Where(guest => guest.Number != host).DistinctBy(guest => guest.Number).Take(MaxUserCount - 1)],
            Kicked = [.. change.Kicked.Where(number => number != host).Distinct()],
            StartHostUser = change.StartHostUser,
            PlayedAt = status == CoopRoomStatus.Play ? PlayedAt ?? now : PlayedAt,
            CheckedInAt = now,
        };
    }

    public void EnsurePlayable(AccountNumber player, long masterQuestChapterId)
    {
        if (Kicked.Contains(player))
        {
            throw new GameException(GameErrorType.CoopRoomKicked, $"The host removed player {player.Value} from co-op room {Number}.");
        }

        if (MasterQuestChapterId != masterQuestChapterId)
        {
            throw new GameException(
                GameErrorType.CoopRoomGone,
                $"Co-op room {Number} is for chapter {MasterQuestChapterId}, not {masterQuestChapterId}.");
        }
    }

    private bool TakesOver(AccountNumber by, CoopRoomChange change) =>
        change.Host.Number == by && Guests.Any(guest => guest.Number == by) && !Kicked.Contains(by);
}
