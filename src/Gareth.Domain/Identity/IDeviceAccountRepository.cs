using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public interface IDeviceAccountRepository
{
    Task<AccountNumber> NextNumberAsync();

    Task EnsureNumberUsedAsync(AccountNumber number);

    Task AddAsync(DeviceAccount account);

    Task<bool> TryMoveAsync(AccountNumber from, DeviceAccount moved);

    Task ReplaceAsync(DeviceAccount account);

    Task<DeviceAccount?> GetByUuidAsync(GglUuid uuid);

    Task<DeviceAccount?> GetByNumberAsync(AccountNumber number);

    Task<IReadOnlyList<DeviceAccount>> ListAsync();

    Task<int> CountAsync();
}
