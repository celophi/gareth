using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Gareth.Infrastructure.Providers.Signing;

internal sealed partial class ResponseSigningKeyLoader(
    IResponseSigningProvider signingProvider, ILogger<ResponseSigningKeyLoader> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        LogKey(logger, signingProvider.PublicKeyFingerprint);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(LogLevel.Information, "Signing responses with the key with fingerprint {Fingerprint}")]
    private static partial void LogKey(ILogger logger, string fingerprint);
}
