using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure.Providers.Database;

internal sealed class DatabaseInitializer(IGameDatabaseProvider database) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => database.InitializeAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
