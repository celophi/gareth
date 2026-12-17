using Microsoft.AspNetCore.TestHost;

namespace Gareth.Api.Tests.Common;

public sealed class WebApplicationFactoryFixture : IDisposable
{
    private const int BinDepthToRepositoryRoot = 6;

    private readonly BehavioralTestContext<Program> _context = new(CommandLineArguments());

    public static Dictionary<string, object> CommandLineArguments() => new()
    {
        ["Admin:ApiKey"] = Defaults.AdminKey,
        ["ConnectionStrings:Gareth"] = "mongodb://localhost:27017/gareth-behavioral-tests",
        ["Signing:PrivateKeyPath"] = "behavioral-tests-use-a-mock.pem",
        ["Game:CatalogHash"] = string.Empty,
        ["MasterData:Directory"] = RepositoryPath("build", "master"),
        ["Cdn:Directory"] = RepositoryPath("build", "cdn"),
        ["Cdn:ApkPackDirectory"] = RepositoryPath("extracted", "raw", "assets", "assetpack"),
    };

    public Mock<T> Mock<T>(MockBehavior behavior = MockBehavior.Default)
        where T : class =>
        _context.Mock<T>(behavior);

    public HttpClient CreateClient() => _context.CreateClient();

    public TestServer Server => _context.Server;

    public void Dispose() => _context.Dispose();

    private static string RepositoryPath(params string[] parts) =>
        Path.GetFullPath(Path.Combine([AppContext.BaseDirectory, .. Enumerable.Repeat("..", BinDepthToRepositoryRoot), .. parts]));
}
