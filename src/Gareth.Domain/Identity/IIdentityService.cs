namespace Gareth.Domain.Identity;

public interface IIdentityService
{
    Task<DeviceAccount> RegisterAsync(string? deviceId, string? devicePublicKey);

    Task<DeviceAccount> GetByUuidAsync(string? uuid);
}
