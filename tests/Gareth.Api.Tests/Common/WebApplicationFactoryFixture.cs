namespace Gareth.Api.Tests.Common;

public class WebApplicationFactoryFixture : BehavioralTestContextFixture<Program>
{
    private const int BinDepthToRepositoryRoot = 6;

    protected override Dictionary<string, object>? CommandLineArguments() => new()
    {
        ["Admin:ApiKey"] = Defaults.AdminKey,
        ["ConnectionStrings:Gareth"] = "mongodb://localhost:27017/gareth-behavioral-tests",
        ["Signing:PrivateKeyPath"] = "behavioral-tests-use-a-mock.pem",
        ["Game:CatalogHash"] = string.Empty,
        ["MasterData:Directory"] = RepositoryPath("build", "master"),
        ["Cdn:Directory"] = RepositoryPath("build", "cdn"),
        ["Cdn:ApkPackDirectory"] = RepositoryPath("extracted", "raw", "assets", "assetpack"),
    };

    private static string RepositoryPath(params string[] parts) =>
        Path.GetFullPath(Path.Combine([AppContext.BaseDirectory, .. Enumerable.Repeat("..", BinDepthToRepositoryRoot), .. parts]));
}
