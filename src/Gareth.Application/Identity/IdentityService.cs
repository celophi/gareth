using Gareth.Domain.Friends;
using Gareth.Domain.Identity;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Identity;

internal class IdentityService(
    IDeviceAccountRepository deviceAccountRepository,
    IDataTransferRepository dataTransferRepository,
    IFriendshipRepository friendshipRepository,
    IReceivedRequestProvider receivedRequestProvider,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : IIdentityService
{
    public async Task<DeviceAccount> RegisterAsync(string? deviceId, string? devicePublicKey)
    {
        var publicKey = DevicePublicKey.ParseVerifiable(devicePublicKey);

        var account = DeviceAccount.Register(
            await deviceAccountRepository.NextNumberAsync(),
            GglUuid.New(guidProvider.NewGuid()),
            deviceId,
            publicKey,
            timeProvider.GetUtcNow());
        await deviceAccountRepository.AddAsync(account);

        return account;
    }

    public async Task<DeviceAccount> AuthenticateAsync(string? uuid, RequestSignature signature) =>
        Authenticate(await deviceAccountRepository.GetByUuidAsync(GglUuid.Parse(uuid)), signature);

    public async Task<DeviceAccount> AuthenticateAsync(AccountNumber number, RequestSignature signature) =>
        Authenticate(await deviceAccountRepository.GetByNumberAsync(number), signature);

    public async Task<DeviceAccount> AuthenticateOnceAsync(AccountNumber number, RequestSignature signature, DateTimeOffset? sentAt)
    {
        var account = await AuthenticateAsync(number, signature);

        var now = timeProvider.GetUtcNow();
        if (sentAt is not { } sent || (now - sent).Duration() > RequestSignature.ClockTolerance)
        {
            throw new GameException(GameErrorType.RequestExpired);
        }

        return await receivedRequestProvider.TryAddAsync(signature.ContentHash(), sent + RequestSignature.ClockTolerance)
            ? account
            : throw new GameException(GameErrorType.RequestRepeated);
    }

    public async Task<DeviceAccount> UnlinkAsync(AccountNumber number)
    {
        var account = await deviceAccountRepository.GetByNumberAsync(number)
            ?? throw new GameException(GameErrorType.AccountNotFound);

        await dataTransferRepository.DeleteAsync(account.Number);
        await friendshipRepository.DeleteAllOfAsync(account.Number);

        var moved = account.MovedTo(await deviceAccountRepository.NextNumberAsync());
        if (!await deviceAccountRepository.TryMoveAsync(account.Number, moved))
        {
            throw new GameException(GameErrorType.ChangedConcurrently, $"Another request gave account {account.Number.Value} back while it moved.");
        }

        return moved;
    }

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

        if (string.IsNullOrWhiteSpace(devicePublicKey) || !DevicePublicKey.Parse(devicePublicKey).CanVerify())
        {
            throw new GameException(
                GameErrorType.ImportInvalid,
                "The import needs the device's RSA public key in PEM form. Without it the server cannot check the device's requests.");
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
            DevicePublicKey.Parse(devicePublicKey),
            timeProvider.GetUtcNow());
        await deviceAccountRepository.AddAsync(account);

        return account;
    }

    private static DeviceAccount Authenticate(DeviceAccount? account, RequestSignature signature)
    {
        if (account is null)
        {
            throw new GameException(GameErrorType.AccountNotFound);
        }

        return signature.IsMadeWith(account.PublicKey) ? account : throw new GameException(GameErrorType.SignatureInvalid);
    }
}
