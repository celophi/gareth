using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Tests.Common;

internal static class TestCoopRooms
{
    public const string RoomId = "room-1";
    public const int RoomNumber = 12345678;
    public const long ChapterId = 210038001105;
    public const string PhotonRoomName = "5b7fe395-2e80-48c3-8605-79db161f3123";

    public static CoopRoomDataModel Room(
        long host = Defaults.AccountNumber,
        string id = RoomId,
        int number = RoomNumber,
        int status = 1,
        long checkedInAt = Defaults.UtcNowUnixSeconds) => new()
        {
            Id = id,
            Number = number,
            MasterQuestChapterId = ChapterId,
            Status = status,
            Message = "Let's go",
            Host = new CoopRoomHostDataModel
            {
                Number = host,
                Name = $"Host {host}",
                Level = 12,
                MasterUserTitleId = 15001010002,
                MasterCharacterId = 600211101001,
                CharacterLevel = 30,
                CharacterRarity = 4,
            },
            MaxUserCount = 3,
            PhotonRoomName = PhotonRoomName,
            ApplicationVersion = "1.13.1",
            OpenedAt = checkedInAt - 30,
            CheckedInAt = checkedInAt,
        };

    public static CoopRoomGuestDataModel Guest(long number, int seat) => new() { Number = number, Seat = seat };
}
