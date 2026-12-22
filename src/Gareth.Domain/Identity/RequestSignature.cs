using System.Security.Cryptography;

namespace Gareth.Domain.Identity;

public sealed record RequestSignature(string? Value, IReadOnlyList<byte[]> PossibleContents)
{
    public static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public bool IsMadeWith(DevicePublicKey publicKey) => PossibleContents.Any(content => publicKey.Verifies(content, Value));

    public string ContentHash() => Convert.ToHexStringLower(SHA256.HashData(PossibleContents[0]));
}
