using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class DeviceAccountRepository(IGameDatabaseProvider database) : IDeviceAccountRepository
{
    public async Task<AccountNumber> NextNumberAsync() => AccountNumber.From(await database.NextAccountNumberAsync());

    public Task EnsureNumberUsedAsync(AccountNumber number) => database.SetAccountNumberFloorAsync(number.Value);

    public Task AddAsync(DeviceAccount account) => database.InsertAccountAsync(DataModelOf(account));

    public async Task<bool> TryMoveAsync(AccountNumber from, DeviceAccount moved) =>
        await database.MoveAccountAsync(from.Value, DataModelOf(moved)) == DocumentSave.Saved;

    public Task ReplaceAsync(DeviceAccount account) => database.ReplaceAccountAsync(DataModelOf(account));

    public async Task<DeviceAccount?> GetByUuidAsync(GglUuid uuid) => MapOrNull(await database.GetAccountByUuidAsync(uuid.Value));

    public async Task<DeviceAccount?> GetByNumberAsync(AccountNumber number) =>
        MapOrNull(await database.GetAccountByNumberAsync(number.Value));

    public async Task<IReadOnlyList<DeviceAccount>> ListAsync() => [.. (await database.ListAccountsAsync()).Select(Map)];

    public Task<int> CountAsync() => database.CountAccountsAsync();

    private static AccountDataModel DataModelOf(DeviceAccount account) => new()
    {
        Number = account.Number.Value,
        Uuid = account.Uuid.Value,
        DeviceId = account.DeviceId,
        DevicePublicKey = account.PublicKey.Pem,
        RegisteredAt = account.RegisteredAt.ToUnixTimeSeconds(),
    };

    private static DeviceAccount? MapOrNull(AccountDataModel? account) => account is null ? null : Map(account);

    private static DeviceAccount Map(AccountDataModel account) => DeviceAccount.Reconstitute(
        AccountNumber.From(account.Number),
        GglUuid.Parse(account.Uuid),
        account.DeviceId,
        DevicePublicKey.Parse(account.DevicePublicKey),
        DateTimeOffset.FromUnixTimeSeconds(account.RegisteredAt));
}
