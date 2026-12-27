using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Identity;

public interface IDataTransferService
{
    Task<DataTransfer> IssueCodeAsync(DeviceAccount account, bool renew);

    Task SetPasswordAsync(DeviceAccount account, string? password);

    Task<VerifiedTransfer> VerifyAsync(string? code, string? password);

    Task EnsureVerifiedAsync(AccountNumber number);

    Task<DeviceAccount> CompleteAsync(string? token, string? uuid, string? deviceId, string? devicePublicKey);
}
