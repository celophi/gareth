namespace Gareth.Api.Tests.Common;

public class WebApplicationFactoryFixture : BehavioralTestContextFixture<Program>
{
    protected override Dictionary<string, object>? CommandLineArguments() => new()
    {
        ["Admin:ApiKey"] = Defaults.AdminKey,
        ["ConnectionStrings:Gareth"] = "mongodb://localhost:27017/gareth-behavioral-tests",
        ["Signing:PrivateKeyPath"] = "behavioral-tests-use-a-mock.pem",
    };
}
