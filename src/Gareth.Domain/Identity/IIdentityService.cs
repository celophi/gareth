namespace Gareth.Domain.Identity;

public interface IIdentityService
{
    Task<DeviceAccount> RegisterAsync(string? deviceId, string? devicePublicKey);

    Task<DeviceAccount> GetByUuidAsync(string? uuid);

    Task<DeviceAccount> ImportAsync(string? uuid, long? accountNumber, string? deviceId, string? devicePublicKey);
}
