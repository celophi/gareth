using Gareth.Infrastructure.Providers.Signing;
using Microsoft.Extensions.Logging;

namespace Gareth.Api.Tests.Unit.Providers;

public sealed class ResponseSigningKeyLoaderTests
{
    [Fact(DisplayName = "Response signing key loader should log the key's fingerprint when the server starts")]
    public async Task Test1()
    {
        Given("a signing provider with a key");
        var signingProvider = new Mock<IResponseSigningProvider>();
        signingProvider.Setup(provider => provider.PublicKeyFingerprint).Returns("ab12");
        var logger = new Mock<ILogger<ResponseSigningKeyLoader>>();
        logger.Setup(log => log.IsEnabled(LogLevel.Information)).Returns(true);
        var loader = new ResponseSigningKeyLoader(signingProvider.Object, logger.Object);

        When("the server starts and stops");
        await loader.StartAsync(TestContext.Current.CancellationToken);
        await loader.StopAsync(TestContext.Current.CancellationToken);

        Then("I expect the fingerprint in the log");
        logger.Invocations
            .Where(invocation => invocation.Method.Name == nameof(ILogger.Log))
            .Should().ContainSingle()
            .Which.Arguments[2].Should().BeAssignableTo<object>()
            .Which.ToString().Should().Contain("ab12");
    }
}
