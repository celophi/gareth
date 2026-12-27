using System.Text.Json.Nodes;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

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

    public static JsonObject Request(params (string Name, JsonNode? Value)[] fields)
    {
        var request = new JsonObject();
        foreach (var (name, value) in fields)
        {
            request[name] = value;
        }

        request["hdr"] = Defaults.Hdr;

        return request;
    }

    public static void SetUpCoopRooms(this Mock<IGameDatabaseProvider> mock, Func<List<CoopRoomDataModel>> rooms)
    {
        mock.Setup(a => a.InsertCoopRoomAsync(It.IsAny<CoopRoomDataModel>()))
            .ReturnsAsync((CoopRoomDataModel room) =>
            {
                if (rooms().Any(stored => stored.Number == room.Number))
                {
                    return false;
                }

                rooms().Add(room);

                return true;
            });
        mock.Setup(a => a.GetCoopRoomAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => rooms().FirstOrDefault(room => room.Id == id));
        mock.Setup(a => a.GetCoopRoomByNumberAsync(It.IsAny<int>()))
            .ReturnsAsync((int number) => rooms().FirstOrDefault(room => room.Number == number));
        mock.Setup(a => a.ListOpenCoopRoomsAsync(It.IsAny<long?>(), It.IsAny<long>(), It.IsAny<int>()))
            .ReturnsAsync((long? chapterId, long checkedInSince, int limit) =>
            [
                .. rooms()
                    .Where(room => (chapterId is null || room.MasterQuestChapterId == chapterId) && room.Status == 1 && room.CheckedInAt >= checkedInSince)
                    .OrderByDescending(room => room.CheckedInAt)
                    .Take(limit),
            ]);
        mock.Setup(a => a.SaveCoopRoomAsync(It.IsAny<CoopRoomDataModel>()))
            .ReturnsAsync((CoopRoomDataModel room) =>
            {
                var list = rooms();
                var index = list.FindIndex(stored => stored.Id == room.Id && stored.Version == room.Version);
                if (index < 0)
                {
                    return DocumentSave.Conflict;
                }

                list[index] = room with { Version = room.Version + 1 };

                return DocumentSave.Saved;
            });
    }
}
