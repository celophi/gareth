using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure.Providers.ReceivedRequests;

internal sealed class ReceivedRequestsInitializer(MongoReceivedRequestProvider receivedRequests) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => receivedRequests.InitializeAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
