namespace Gareth.Api.Tests.Common;

public sealed class CoopOffWebApplicationFactoryFixture : IMockSource, IDisposable
{
    private readonly BehavioralTestContext<Program> _context = new(Arguments());

    public Mock<T> Mock<T>(MockBehavior behavior = MockBehavior.Default)
        where T : class =>
        _context.Mock<T>(behavior);

    public HttpClient CreateClient() => _context.CreateClient();

    public void Dispose() => _context.Dispose();

    private static Dictionary<string, object> Arguments()
    {
        var arguments = WebApplicationFactoryFixture.CommandLineArguments();
        arguments["Coop:PhotonAppId"] = string.Empty;

        return arguments;
    }
}
