using Gareth.Domain.Identity;
using Gareth.Domain.SharedKernel;

namespace Gareth.Application.Identity;

public interface IIdentityService
{
    Task<DeviceAccount> RegisterAsync(string? deviceId, string? devicePublicKey);

    Task<DeviceAccount> AuthenticateAsync(string? uuid, RequestSignature signature);

    Task<DeviceAccount> AuthenticateAsync(AccountNumber number, RequestSignature signature);

    Task<DeviceAccount> AuthenticateOnceAsync(AccountNumber number, RequestSignature signature, DateTimeOffset? sentAt);

    Task<DeviceAccount> UnlinkAsync(AccountNumber number);

    Task<DeviceAccount> ImportAsync(string? uuid, long? accountNumber, string? deviceId, string? devicePublicKey);
}
