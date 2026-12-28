namespace Gareth.Infrastructure.Tests;

public static class Defaults
{
    public static readonly DateTimeOffset UtcNow = new(2026, 12, 13, 9, 30, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset RegisteredAt = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    public const long UtcNowUnixSeconds = 1797154200;
    public const long RegisteredAtUnixSeconds = 1796112000;
    public const string Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90";
    public const long AccountNumber = 1;
    public const string DeviceId = "==DLuMmZ2xmL3L2Z0DQZjpmZ";
    public const string DevicePublicKey =
        "-----BEGIN PUBLIC KEY-----\nMFwwDQYJKoZIhvcNAQEBBQADSwAwSAJBAMB8CXEawiYkqe/xjhO6mAjs3R9ce/DqVrQHfOToKeqriUoOFERxEIxHi7TOzevIVPpoJS3PqP7ofyeyms7Z6tMCAwEAAQ==\n-----END PUBLIC KEY-----\n";
}
