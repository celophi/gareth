using Microsoft.AspNetCore.TestHost;

namespace Gareth.Api.Tests.Common;

public sealed class WebApplicationFactoryFixture : IMockSource, IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(CommandLineArguments());

    public static Dictionary<string, object> CommandLineArguments() => new()
    {
        ["Admin:ApiKey"] = Defaults.AdminKey,
        ["ConnectionStrings:Gareth"] = "mongodb://localhost:27017/gareth-behavioral-tests",
        ["Signing:PrivateKeyPath"] = "behavioral-tests-use-a-mock.pem",
        ["Game:CatalogHash"] = string.Empty,
        ["MasterData:Directory"] = EmptyMasterData.Directory,
        ["Cdn:Directory"] = NoGameFiles("cdn"),
        ["Cdn:ApkPackDirectory"] = NoGameFiles("assetpacks"),
        ["Limits:NewAccountsPerHour"] = 0,
        ["Limits:RequestsPerMinute"] = 0,
        ["Limits:AssetMegabytesPerDay"] = 0,
        ["Coop:PhotonAppId"] = Defaults.PhotonAppId,
    };

    public Mock<T> Mock<T>(MockBehavior behavior = MockBehavior.Default)
        where T : class =>
        _context.Mock<T>(behavior);

    public HttpClient CreateClient() => _context.CreateClient();

    public TestServer Server => _context.Server;

    public void Dispose() => _context.Dispose();

    private static string NoGameFiles(string folder) =>
        Path.Combine(AppContext.BaseDirectory, "no-game-files", folder);
}
