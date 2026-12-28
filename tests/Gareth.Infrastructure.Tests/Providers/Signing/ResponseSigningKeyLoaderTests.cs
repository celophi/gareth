using Gareth.Infrastructure.Providers.Signing;
using Microsoft.Extensions.Logging;

namespace Gareth.Infrastructure.Tests.Providers.Signing;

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

        When("the server starts");
        await loader.StartAsync(TestContext.Current.CancellationToken);

        Then("I expect the fingerprint in the log");
        logger.Invocations
            .Where(invocation => invocation.Method.Name == nameof(ILogger.Log))
            .Should().ContainSingle()
            .Which.Arguments[2].Should().BeAssignableTo<object>()
            .Which.ToString().Should().Contain("ab12");
    }

    [Fact(DisplayName = "Response signing key loader should log nothing more when the server stops")]
    public async Task Test2()
    {
        Given("a loader that logged its key's fingerprint when the server started");
        var signingProvider = new Mock<IResponseSigningProvider>();
        signingProvider.Setup(provider => provider.PublicKeyFingerprint).Returns("ab12");
        var logger = new Mock<ILogger<ResponseSigningKeyLoader>>();
        logger.Setup(log => log.IsEnabled(LogLevel.Information)).Returns(true);
        var loader = new ResponseSigningKeyLoader(signingProvider.Object, logger.Object);
        await loader.StartAsync(TestContext.Current.CancellationToken);

        When("the server stops");
        await loader.StopAsync(TestContext.Current.CancellationToken);

        Then("I expect only the one log entry");
        logger.Invocations.Where(invocation => invocation.Method.Name == nameof(ILogger.Log)).Should().ContainSingle();
    }
}
