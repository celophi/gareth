using Gareth.Domain.Players;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class PlayerRepository(IGameDatabaseProvider database) : IPlayerRepository
{
    public async Task<Player> AddIfAbsentAsync(Player player)
    {
        await database.InsertPlayerIfAbsentAsync(Map(player));

        return await GetByNumberAsync(player.Number)
            ?? throw new InvalidOperationException($"Player '{player.Number}' was not stored.");
    }

    public async Task<Player?> GetByNumberAsync(AccountNumber number) =>
        await database.GetPlayerByNumberAsync(number.Value) is { } player ? Map(player) : null;

    public async Task<IReadOnlyList<Player>> ListAsync() => [.. (await database.ListPlayersAsync()).Select(Map)];

    private static Player Map(PlayerDataModel player) => Player.Reconstitute(
        AccountNumber.From(player.Number),
        new PlayerProfile(player.Name, player.Comment, (Gender)player.Gender, player.FavoriteMasterCharacterId),
        player.CompletedTutorialIds,
        DateTimeOffset.FromUnixTimeSeconds(player.RegisteredAt));

    private static PlayerDataModel Map(Player player) => new()
    {
        Number = player.Number.Value,
        Name = player.Profile.Name,
        Comment = player.Profile.Comment,
        Gender = (int)player.Profile.Gender,
        FavoriteMasterCharacterId = player.Profile.FavoriteMasterCharacterId,
        CompletedTutorialIds = [.. player.CompletedTutorialIds],
        RegisteredAt = player.RegisteredAt.ToUnixTimeSeconds(),
    };
}
