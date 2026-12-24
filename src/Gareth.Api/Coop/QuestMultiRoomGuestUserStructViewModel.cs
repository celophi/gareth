using Gareth.Domain.Coop;

namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomGuestUserStructViewModel(long UserId, int Number)
{
    public static QuestMultiRoomGuestUserStructViewModel From(CoopRoomGuest guest) => new(Domain.Players.UserId.For(guest.Number).Value, guest.Seat);
}
