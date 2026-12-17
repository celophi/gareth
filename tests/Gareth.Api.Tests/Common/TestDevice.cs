using System.Security.Cryptography;
using System.Text;
using Gareth.Infrastructure.Providers.Database.DataModels;

namespace Gareth.Api.Tests.Common;

internal static class TestDevice
{
    private const int KeySize = 1024;

    private static readonly RSA Key = RSA.Create(KeySize);
    private static readonly RSA OtherKey = RSA.Create(KeySize);

    public static AccountDataModel Account { get; } = new()
    {
        Number = Defaults.AccountNumber,
        Uuid = Defaults.Uuid,
        DeviceId = Defaults.DeviceId,
        DevicePublicKey = Key.ExportSubjectPublicKeyInfoPem(),
        RegisteredAt = Defaults.RegisteredAtUnixSeconds,
    };

    public static string Sign(byte[] content) => SignWith(Key, content);

    public static string Sign(string content) => Sign(Encoding.UTF8.GetBytes(content));

    public static string SignAsAnotherDevice(byte[] content) => SignWith(OtherKey, content);

    private static string SignWith(RSA key, byte[] content) =>
        Convert.ToBase64String(key.SignData(content, HashAlgorithmName.SHA1, RSASignaturePadding.Pkcs1));
}
