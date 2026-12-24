using Gareth.Domain.Coop;

namespace Gareth.Api.Coop;

public sealed record QuestMultiOpenRequestViewModel(
    long MasterQuestChapterId,
    bool? NeedsNumber,
    int? MinCharacterLevel,
    bool? IsCleared,
    bool? CanAutoPlay,
    string? Message,
    string? PhotonRoomName)
{
    public CoopRoomOpening ToOpening() => new(
        MasterQuestChapterId,
        new CoopRoomSettings(NeedsNumber ?? false, MinCharacterLevel ?? 0, IsCleared ?? false, CanAutoPlay ?? false, Message ?? string.Empty),
        PhotonRoomName ?? string.Empty);
}
