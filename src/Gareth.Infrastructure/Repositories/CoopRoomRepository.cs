using Gareth.Domain.Coop;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class CoopRoomRepository(IGameDatabaseProvider database) : ICoopRoomRepository
{
    public const int ListedRooms = 50;

    public Task<bool> AddAsync(CoopRoom room) => database.InsertCoopRoomAsync(Map(room));

    public async Task<CoopRoom?> FindAsync(string id) => await database.GetCoopRoomAsync(id) is { } data ? Unmap(data) : null;

    public async Task<CoopRoom?> FindByNumberAsync(int number) => await database.GetCoopRoomByNumberAsync(number) is { } data ? Unmap(data) : null;

    public async Task<IReadOnlyList<CoopRoom>> ListOpenAsync(long? masterQuestChapterId, DateTimeOffset checkedInSince) =>
        [.. (await database.ListOpenCoopRoomsAsync(masterQuestChapterId, checkedInSince.ToUnixTimeSeconds(), ListedRooms)).Select(Unmap)];

    public async Task<bool> TrySaveAsync(CoopRoom room) => await database.SaveCoopRoomAsync(Map(room)) == DocumentSave.Saved;

    public Task CloseHostedByAsync(AccountNumber host) => database.CloseCoopRoomsHostedByAsync(host.Value);

    public Task DeleteCheckedInBeforeAsync(DateTimeOffset checkedInBefore) =>
        database.DeleteCoopRoomsCheckedInBeforeAsync(checkedInBefore.ToUnixTimeSeconds());

    private static CoopRoomDataModel Map(CoopRoom room) => new()
    {
        Id = room.Id,
        Number = room.Number,
        MasterQuestChapterId = room.MasterQuestChapterId,
        Status = (int)room.Status,
        NeedsNumber = room.Settings.NeedsNumber,
        MinCharacterLevel = room.Settings.MinCharacterLevel,
        IsCleared = room.Settings.IsCleared,
        CanAutoPlay = room.Settings.CanAutoPlay,
        Message = room.Settings.Message,
        Host = new CoopRoomHostDataModel
        {
            Number = room.Host.Number.Value,
            Name = room.Host.Name,
            Level = room.Host.Level,
            MasterUserTitleId = room.Host.MasterUserTitleId,
            MasterCharacterId = room.Host.MasterCharacterId,
            CharacterLevel = room.Host.CharacterLevel,
            CharacterRarity = room.Host.CharacterRarity,
        },
        Guests = [.. room.Guests.Select(guest => new CoopRoomGuestDataModel { Number = guest.Number.Value, Seat = guest.Seat })],
        Kicked = [.. room.Kicked.Select(number => number.Value)],
        MaxUserCount = room.MaxUserCount,
        PhotonRoomName = room.PhotonRoomName,
        StartHostUser = room.StartHostUser,
        ApplicationVersion = room.ApplicationVersion,
        AssetHash = room.AssetHash,
        OpenedAt = room.OpenedAt.ToUnixTimeSeconds(),
        PlayedAt = room.PlayedAt?.ToUnixTimeSeconds(),
        CheckedInAt = room.CheckedInAt.ToUnixTimeSeconds(),
        Version = room.Version,
    };

    private static CoopRoom Unmap(CoopRoomDataModel data) => new(
        data.Id,
        data.Number,
        data.MasterQuestChapterId,
        (CoopRoomStatus)data.Status,
        new CoopRoomSettings(data.NeedsNumber, data.MinCharacterLevel, data.IsCleared, data.CanAutoPlay, data.Message),
        new CoopRoomHost(
            AccountNumber.From(data.Host.Number),
            data.Host.Name,
            data.Host.Level,
            data.Host.MasterUserTitleId,
            data.Host.MasterCharacterId,
            data.Host.CharacterLevel,
            data.Host.CharacterRarity),
        [.. data.Guests.Select(guest => new CoopRoomGuest(AccountNumber.From(guest.Number), guest.Seat))],
        [.. data.Kicked.Select(AccountNumber.From)],
        data.MaxUserCount,
        data.PhotonRoomName,
        data.StartHostUser,
        data.ApplicationVersion,
        data.AssetHash,
        DateTimeOffset.FromUnixTimeSeconds(data.OpenedAt),
        data.PlayedAt is { } playedAt ? DateTimeOffset.FromUnixTimeSeconds(playedAt) : null,
        DateTimeOffset.FromUnixTimeSeconds(data.CheckedInAt),
        data.Version);
}
