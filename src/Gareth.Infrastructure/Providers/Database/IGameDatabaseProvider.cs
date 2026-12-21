using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Providers.Database;

internal interface IGameDatabaseProvider
{
    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task<long> NextAccountNumberAsync();

    Task SetAccountNumberFloorAsync(long number);

    Task InsertAccountAsync(AccountDataModel account);

    Task<AccountDataModel?> GetAccountByUuidAsync(string uuid);

    Task<AccountDataModel?> GetAccountByNumberAsync(long number);

    Task<List<AccountDataModel>> ListAccountsAsync();

    Task<int> CountAccountsAsync();

    Task<bool> InsertPlayerIfAbsentAsync(PlayerDataModel player);

    Task<PlayerSave> UpdatePlayerAsync(PlayerDataModel player);

    Task<PlayerDataModel?> GetPlayerByNumberAsync(long number);

    Task<List<PlayerDataModel>> ListPlayersAsync();

    Task<List<PlayerDataModel>> ListRankedPlayersAsync(long masterEventId);

    Task<CalendarDataModel?> GetCalendarAsync();

    Task SaveCalendarAsync(CalendarDataModel calendar);
}
