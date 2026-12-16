using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

internal class IdentityService(
    IDeviceAccountRepository deviceAccountRepository,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : IIdentityService
{

    private const string ImportedPublicKey = "-----BEGIN PUBLIC KEY-----\nimported, key not verified\n-----END PUBLIC KEY-----";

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

    public async Task<DeviceAccount> ImportAsync(string? uuid, long? accountNumber, string? deviceId, string? devicePublicKey)
    {
        var parsedUuid = GglUuid.Parse(uuid);

        var existing = await deviceAccountRepository.GetByUuidAsync(parsedUuid);
        if (existing is not null)
        {
            return existing;
        }

        if (accountNumber is not > 0)
        {
            throw new GameException(GameErrorType.ImportInvalid, "The import needs the account number the uuid was issued with.");
        }

        var number = AccountNumber.From(accountNumber.Value);
        if (await deviceAccountRepository.GetByNumberAsync(number) is not null)
        {
            throw new GameException(
                GameErrorType.ImportInvalid,
                $"Account number {number.Value} already belongs to another uuid.");
        }

        await deviceAccountRepository.EnsureNumberUsedAsync(number);

        var account = DeviceAccount.Import(
            number,
            parsedUuid,
            deviceId ?? "imported",
            DevicePublicKey.Parse(string.IsNullOrWhiteSpace(devicePublicKey) ? ImportedPublicKey : devicePublicKey),
            timeProvider.GetUtcNow());
        await deviceAccountRepository.AddAsync(account);

        return account;
    }
}
