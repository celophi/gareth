using Gareth.Domain.Providers.MasterData;
using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure.Providers.MasterData;

internal sealed class MasterDataLoader(IMasterDataProvider masterDataProvider) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        GC.KeepAlive(masterDataProvider);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
