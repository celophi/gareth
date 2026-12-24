using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Coop;

public sealed record CoopRoomChange(
    CoopRoomStatus Status,
    CoopRoomSettings Settings,
    CoopRoomHost Host,
    IReadOnlyList<CoopRoomGuest> Guests,
    IReadOnlyList<AccountNumber> Kicked,
    string StartHostUser);
