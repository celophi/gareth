using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public sealed class DeviceAccount
{
    private DeviceAccount(AccountNumber number, GglUuid uuid, string deviceId, DevicePublicKey publicKey, DateTimeOffset registeredAt)
    {
        Number = number;
        Uuid = uuid;
        DeviceId = deviceId;
        PublicKey = publicKey;
        RegisteredAt = registeredAt;
    }

    public AccountNumber Number { get; }

    public GglUuid Uuid { get; }

    public string DeviceId { get; }

    public DevicePublicKey PublicKey { get; }

    public DateTimeOffset RegisteredAt { get; }

    public XUid XUid => XUid.For(Number);

    public static DeviceAccount Register(
        AccountNumber number,
        GglUuid uuid,
        string? deviceId,
        DevicePublicKey publicKey,
        DateTimeOffset registeredAt) =>
        new(number, uuid, deviceId ?? string.Empty, publicKey, registeredAt);

    public static DeviceAccount Import(
        AccountNumber number,
        GglUuid uuid,
        string? deviceId,
        DevicePublicKey publicKey,
        DateTimeOffset registeredAt) =>
        new(number, uuid, deviceId ?? string.Empty, publicKey, registeredAt);

    public static DeviceAccount Reconstitute(
        AccountNumber number,
        GglUuid uuid,
        string deviceId,
        DevicePublicKey publicKey,
        DateTimeOffset registeredAt) =>
        new(number, uuid, deviceId, publicKey, registeredAt);

    public DeviceAccount MovedTo(AccountNumber number) => new(number, Uuid, DeviceId, PublicKey, RegisteredAt);

    public DeviceAccount TransferredTo(GglUuid uuid, string? deviceId, DevicePublicKey publicKey) =>
        new(Number, uuid, deviceId ?? string.Empty, publicKey, RegisteredAt);

    public override bool Equals(object? obj) => obj is DeviceAccount other && other.Number == Number;

    public override int GetHashCode() => Number.GetHashCode();
}
