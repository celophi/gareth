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
    public async Task<DataTransfer> IssueCodeAsync(DeviceAccount account, bool renew)
    {
        if (!renew && await dataTransferRepository.GetByNumberAsync(account.Number) is { } issued)
        {
            return issued;
        }

        var transfer = DataTransfer.Issue(account.Number, guidProvider.NewGuid(), timeProvider.GetUtcNow());
        await dataTransferRepository.SaveAsync(transfer);

        return transfer;
    }

    public async Task SetPasswordAsync(DeviceAccount account, string? password)
    {
        var transfer = await dataTransferRepository.GetByNumberAsync(account.Number)
            ?? throw new GameException(GameErrorType.TransferCodeNotIssued);

        await dataTransferRepository.SaveAsync(transfer.WithPassword(password, guidProvider.NewGuid()));
    }

    public async Task<VerifiedTransfer> VerifyAsync(string? code, string? password)
    {
        var transfer = await dataTransferRepository.GetByCodeAsync(DataTransfer.NormalizedCode(code))
            ?? throw new GameException(GameErrorType.TransferCodeNotFound);

        var verification = new DataTransferVerification(
            guidProvider.NewGuid().ToString("N"),
            GglUuid.New(guidProvider.NewGuid()),
            timeProvider.GetUtcNow());
        var attempt = transfer.Verify(password, verification);
        await dataTransferRepository.SaveAsync(attempt.Transfer);

        if (!attempt.Succeeded)
        {
            throw new GameException(GameErrorType.TransferPasswordWrong);
        }

        return new VerifiedTransfer(transfer.Number, verification, (await playerRepository.GetByNumberAsync(transfer.Number))?.Gems ?? 0);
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
}
