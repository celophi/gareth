using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure.Calendars;

internal sealed class ServerCalendarLoader(ServerCalendarProvider calendarProvider) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => calendarProvider.LoadAsync();

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
