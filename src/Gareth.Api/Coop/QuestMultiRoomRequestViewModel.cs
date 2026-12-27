using Gareth.Domain.Coop;
using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomRequestViewModel(
    string? QuestMultiRoomId,
    int? Status,
    bool? NeedsNumber,
    int? MinCharacterLevel,
    bool? IsCleared,
    bool? CanAutoPlay,
    string? Message,
    QuestMultiRoomHostUserRequestViewModel? HostUser,
    IReadOnlyList<QuestMultiRoomGuestUserRequestViewModel?>? GuestUsers,
    IReadOnlyList<long>? KickUserIds,
    string? StartHostUser)
{
    internal static readonly QuestMultiRoomRequestViewModel Empty = new(null, null, null, null, null, null, null, null, null, null, null);

    public CoopRoomChange ToChange(AccountNumber sender) => new(
        Enum.IsDefined((CoopRoomStatus)(Status ?? 0)) ? (CoopRoomStatus)(Status ?? 0) : CoopRoomStatus.None,
        new CoopRoomSettings(NeedsNumber ?? false, MinCharacterLevel ?? 0, IsCleared ?? false, CanAutoPlay ?? false, Message ?? string.Empty),
        new CoopRoomHost(
            sender,
            HostUser?.UserName ?? string.Empty,
            HostUser?.UserLevel ?? 0,
            HostUser?.MasterUserTitleId ?? 0,
            HostUser?.MasterCharacterId ?? 0,
            HostUser?.CharacterLevel ?? 0,
            HostUser?.CharacterRarity ?? 0),
        [
            .. (GuestUsers ?? [])
                .OfType<QuestMultiRoomGuestUserRequestViewModel>()
                .Select(guest => (Number: UserId.From(guest.UserId ?? 0)?.AccountNumber, Seat: guest.Number ?? 0))
                .Where(guest => guest.Number is not null)
                .Select(guest => new CoopRoomGuest(guest.Number!, guest.Seat)),
        ],
        [.. (KickUserIds ?? []).Select(UserId.From).OfType<UserId>().Select(userId => userId.AccountNumber)],
        StartHostUser ?? string.Empty);
}
