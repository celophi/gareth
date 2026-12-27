using Gareth.Domain.Coop;
using Gareth.Domain.SharedKernel;

namespace Gareth.Api.Coop;

public sealed record QuestMultiUpdateRequestViewModel(QuestMultiRoomRequestViewModel? Room)
{
    public string? RoomId() => Room is null ? null : Room.QuestMultiRoomId ?? string.Empty;

    public CoopRoomChange ToChange(AccountNumber sender) => (Room ?? QuestMultiRoomRequestViewModel.Empty).ToChange(sender);
}
