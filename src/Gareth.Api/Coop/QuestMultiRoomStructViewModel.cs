using Gareth.Api.Protocol;
using Gareth.Domain.Coop;
using Gareth.Domain.Players;

namespace Gareth.Api.Coop;

public sealed record QuestMultiRoomStructViewModel(
    string QuestMultiRoomId,
    int Number,
    long MasterQuestChapterId,
    int Status,
    bool NeedsNumber,
    int MinCharacterLevel,
    bool IsCleared,
    bool CanAutoPlay,
    string Message,
    string ApplicationVersion,
    string AssetHash,
    QuestMultiRoomHostUserStructViewModel HostUser,
    IReadOnlyList<QuestMultiRoomGuestUserStructViewModel> GuestUsers,
    IReadOnlyList<long> KickUserIds,
    int MaxUserCount,
    PhotonConfigStructViewModel PhotonConfig,
    string PhotonRoomName,
    string? StartHostUser,
    GameTime OpenedAt,
    GameTime PlayedAt)
{
    public static QuestMultiRoomStructViewModel From(CoopRoom room, string photonAppId) => new(
        room.Id,
        room.Number,
        room.MasterQuestChapterId,
        (int)room.Status,
        room.Settings.NeedsNumber,
        room.Settings.MinCharacterLevel,
        room.Settings.IsCleared,
        room.Settings.CanAutoPlay,
        room.Settings.Message,
        room.ApplicationVersion,
        room.AssetHash,
        QuestMultiRoomHostUserStructViewModel.From(room.Host),
        [.. room.Guests.Select(QuestMultiRoomGuestUserStructViewModel.From)],
        [.. room.Kicked.Select(number => UserId.For(number).Value)],
        room.MaxUserCount,
        PhotonConfigStructViewModel.Cloud(photonAppId),
        room.PhotonRoomName,
        room.StartHostUser.Length > 0 ? room.StartHostUser : null,
        GameTime.Of(room.OpenedAt),
        GameTime.Of(room.PlayedAt));
}
