using Gareth.Api.Protocol;

namespace Gareth.Api.Tests;

public static class Defaults
{
    public static readonly Guid AccountGuid = new("a1b2c3d4-e5f6-0718-293a-4b5c6d7e8f90");
    public static readonly DateTimeOffset UtcNow = new(2026, 12, 13, 9, 30, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset RegisteredAt = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    public const long UtcNowUnixSeconds = 1797154200;
    public const long RegisteredAtUnixSeconds = 1796112000;
    public static readonly GameTime UtcNowGameTime = GameTime.Of(UtcNow);
    public static readonly GameTime RegisteredAtGameTime = GameTime.Of(RegisteredAt);
    public const string Uuid = "a1b2c3d4e5f60718293a4b5c6d7e8f90";
    public const long AccountNumber = 1;
    public const string XUid = "1000000000000001";
    public const long UserId = 1000001;
    public const string PlayerId = "1000001";
    public const string DeviceId = "==DLuMmZ2xmL3L2Z0DQZjpmZ";
    public const string DevicePublicKey =
        "-----BEGIN PUBLIC KEY-----\nMFwwDQYJKoZIhvcNAQEBBQADSwAwSAJBAMB8CXEawiYkqe/xjhO6mAjs3R9ce/DqVrQHfOToKeqriUoOFERxEIxHi7TOzevIVPpoJS3PqP7ofyeyms7Z6tMCAwEAAQ==\n-----END PUBLIC KEY-----\n";
    public const string AppId = "701804407732287";
    public const string Signature = "test-signature";
    public const string AdminKey = "test-admin-key";
    public const string Hdr = "test-hdr";

    public const string PhotonAppId = "0f8fad5b-d9cb-469f-a165-70867728950e";
    public const string Authorization =
        "OAuth oauth_consumer_key=\"701804407732287\", xoauth_requestor_id=\"a1b2c3d4e5f60718293a4b5c6d7e8f90\", oauth_signature_method=\"RSA-SHA1\"";
}
