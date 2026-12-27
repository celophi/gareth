using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public interface IDataTransferRepository
{
    Task<DataTransfer?> GetByNumberAsync(AccountNumber number);

    Task<DataTransfer?> GetByCodeAsync(string code);

    Task<DataTransfer?> GetByTokenAsync(string token);

    Task<bool> TrySaveAsync(DataTransfer transfer);

    Task DeleteAsync(AccountNumber number);
}
