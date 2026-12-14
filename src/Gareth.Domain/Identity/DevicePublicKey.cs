using Gareth.Domain.SharedKernel;

namespace Gareth.Domain.Identity;

public sealed record DevicePublicKey
{
    private DevicePublicKey(string pem)
    {
        Pem = pem;
    }

    public string Pem { get; }

    public static DevicePublicKey Parse(string? pem) =>
        string.IsNullOrWhiteSpace(pem) ? throw new GameException(GameErrorType.DevicePublicKeyMissing) : new DevicePublicKey(pem);

    public override string ToString() => Pem;
}
