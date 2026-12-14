using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

internal class IdentityService(
    IDeviceAccountRepository deviceAccountRepository,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : IIdentityService
{
    public async Task<DeviceAccount> RegisterAsync(string? deviceId, string? devicePublicKey)
    {
        var publicKey = DevicePublicKey.Parse(devicePublicKey);

        var account = DeviceAccount.Register(
            await deviceAccountRepository.NextNumberAsync(),
            GglUuid.New(guidProvider.NewGuid()),
            deviceId,
            publicKey,
            timeProvider.GetUtcNow());
        await deviceAccountRepository.AddAsync(account);

        return account;
    }

    public async Task<DeviceAccount> GetByUuidAsync(string? uuid) =>
        await deviceAccountRepository.GetByUuidAsync(GglUuid.Parse(uuid))
            ?? throw new GameException(GameErrorType.AccountNotFound);
}
