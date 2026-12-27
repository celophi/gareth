using Gareth.Application.Saving;
using Gareth.Domain.Identity;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Identity;

internal class DataTransferService(
    IDataTransferRepository dataTransferRepository,
    IDeviceAccountRepository deviceAccountRepository,
    IPlayerRepository playerRepository,
    IGuidProvider guidProvider,
    TimeProvider timeProvider) : IDataTransferService
{
    public Task<DataTransfer> IssueCodeAsync(DeviceAccount account, bool renew) =>
        SaveTries.RepeatAsync(NameOf(account.Number), async () =>
        {
            var issued = await dataTransferRepository.GetByNumberAsync(account.Number);
            if (issued is not null && !renew)
            {
                return (issued, true);
            }

            var transfer = issued?.Reissued(guidProvider.NewGuid(), timeProvider.GetUtcNow())
                ?? DataTransfer.Issue(account.Number, guidProvider.NewGuid(), timeProvider.GetUtcNow());

            return (transfer, await dataTransferRepository.TrySaveAsync(transfer));
        });

    public Task SetPasswordAsync(DeviceAccount account, string? password) =>
        SaveTries.RepeatAsync(NameOf(account.Number), async () =>
        {
            var issued = await dataTransferRepository.GetByNumberAsync(account.Number)
                ?? throw new GameException(GameErrorType.TransferCodeNotIssued);
            var transfer = issued.WithPassword(password, guidProvider.NewGuid());

            return (transfer, await dataTransferRepository.TrySaveAsync(transfer));
        });

    public async Task<VerifiedTransfer> VerifyAsync(string? code, string? password)
    {
        var normalizedCode = DataTransfer.NormalizedCode(code);
        var verification = new DataTransferVerification(
            guidProvider.NewGuid().ToString("N"),
            GglUuid.New(guidProvider.NewGuid()),
            timeProvider.GetUtcNow());
        var attempt = await SaveTries.RepeatAsync("The transfer code", async () =>
        {
            var transfer = await dataTransferRepository.GetByCodeAsync(normalizedCode)
                ?? throw new GameException(GameErrorType.TransferCodeNotFound);
            var tried = transfer.Verify(password, verification);

            return (tried, await dataTransferRepository.TrySaveAsync(tried.Transfer));
        });

        if (!attempt.Succeeded)
        {
            throw new GameException(GameErrorType.TransferPasswordWrong);
        }

        var number = attempt.Transfer.Number;

        return new VerifiedTransfer(number, verification, (await playerRepository.GetByNumberAsync(number))?.Gems ?? 0);
    }

    public async Task EnsureVerifiedAsync(AccountNumber number)
    {
        if (await dataTransferRepository.GetByNumberAsync(number) is not { } transfer || !transfer.IsVerifiedAt(timeProvider.GetUtcNow()))
        {
            throw new GameException(GameErrorType.TransferNotVerified);
        }
    }

    public async Task<DeviceAccount> CompleteAsync(string? token, string? uuid, string? deviceId, string? devicePublicKey)
    {
        var transfer = (string.IsNullOrEmpty(token) ? null : await dataTransferRepository.GetByTokenAsync(token))
            ?? throw new GameException(GameErrorType.TransferTokenInvalid);
        var now = timeProvider.GetUtcNow();
        var verification = transfer.Completing(token, uuid, now);

        var publicKey = DevicePublicKey.ParseVerifiable(devicePublicKey);

        var account = await deviceAccountRepository.GetByNumberAsync(transfer.Number) is { } existing
            ? existing.TransferredTo(verification.Uuid, deviceId, publicKey)
            : DeviceAccount.Register(transfer.Number, verification.Uuid, deviceId, publicKey, now);
        await deviceAccountRepository.ReplaceAsync(account);
        await dataTransferRepository.DeleteAsync(transfer.Number);

        return account;
    }

    private static string NameOf(AccountNumber number) => $"The transfer code of account {number.Value}";
}
