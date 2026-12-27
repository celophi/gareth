using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Infrastructure.Repositories;

internal class DataTransferRepository(IGameDatabaseProvider database) : IDataTransferRepository
{
    public async Task<DataTransfer?> GetByNumberAsync(AccountNumber number) =>
        MapOrNull(await database.GetDataTransferByNumberAsync(number.Value));

    public async Task<DataTransfer?> GetByCodeAsync(string code) => MapOrNull(await database.GetDataTransferByCodeAsync(code));

    public async Task<DataTransfer?> GetByTokenAsync(string token) => MapOrNull(await database.GetDataTransferByTokenAsync(token));

    public async Task<bool> TrySaveAsync(DataTransfer transfer) => await database.SaveDataTransferAsync(new DataTransferDataModel
    {
        Number = transfer.Number.Value,
        Code = transfer.Code,
        IssuedAt = transfer.IssuedAt.ToUnixTimeSeconds(),
        PasswordHash = transfer.PasswordHash,
        FailedTries = transfer.FailedTries,
        Token = transfer.Verification?.Token,
        TransferUuid = transfer.Verification?.Uuid.Value,
        VerifiedAt = transfer.Verification?.VerifiedAt.ToUnixTimeSeconds(),
        Version = transfer.Version,
    }) == DocumentSave.Saved;

    public Task DeleteAsync(AccountNumber number) => database.DeleteDataTransferAsync(number.Value);

    private static DataTransfer? MapOrNull(DataTransferDataModel? transfer) => transfer is null
        ? null
        : DataTransfer.Reconstitute(
            AccountNumber.From(transfer.Number),
            transfer.Code,
            DateTimeOffset.FromUnixTimeSeconds(transfer.IssuedAt),
            transfer.PasswordHash,
            transfer.FailedTries,
            transfer is { Token: { } token, TransferUuid: { } uuid, VerifiedAt: { } verifiedAt }
                ? new DataTransferVerification(token, GglUuid.Parse(uuid), DateTimeOffset.FromUnixTimeSeconds(verifiedAt))
                : null,
            transfer.Version);
}
