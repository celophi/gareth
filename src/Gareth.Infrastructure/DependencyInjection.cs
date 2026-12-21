using Gareth.Domain.Identity;
using Gareth.Domain.Operations;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Domain.SharedKernel;
using Gareth.Infrastructure.Calendars;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.MasterData;
using Gareth.Infrastructure.Providers.Random;
using Gareth.Infrastructure.Providers.ReceivedRequests;
using Gareth.Infrastructure.Providers.RequestLog;
using Gareth.Infrastructure.Providers.Signing;
using Gareth.Infrastructure.Repositories;
using Gareth.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Gareth.Infrastructure;

public static class DependencyInjection
{
    public const int RequestLogCapacity = 500;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services
            .AddSettings<DatabaseOptions, DatabaseOptionsValidator>(DatabaseOptions.Section)
            .AddSettings<MasterDataOptions, MasterDataOptionsValidator>(MasterDataOptions.Section)
            .AddSettings<SigningOptions, SigningOptionsValidator>(SigningOptions.Section)
            .AddSettings<CalendarOptions, CalendarOptionsValidator>(CalendarOptions.Section);

        services.AddSingleton(provider =>
            GameCalendar.WeeksBack(provider.GetRequiredService<IOptions<CalendarOptions>>().Value.ShiftWeeks));

        services
            .AddTransient<IDeviceAccountRepository, DeviceAccountRepository>()
            .AddTransient<IPlayerRepository, PlayerRepository>()
            .AddTransient<IRequestLogRepository, RequestLogRepository>();

        services.AddSingleton<IGameDatabaseProvider>(provider => new MongoGameDatabaseProvider(
            provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));
        services.AddHostedService<DatabaseInitializer>();

        services.AddSingleton<IReceivedRequestProvider, InMemoryReceivedRequestProvider>();
        services.AddSingleton<IRandomProvider, RandomProvider>();
        services.AddSingleton<IMasterDataProvider>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<MasterDataOptions>>().Value;
            var directory = ContentPaths.Resolve(provider.GetRequiredService<IHostEnvironment>(), options.Directory);
            MasterDataCheck.Ensure(directory, MasterDataProvider.Tables);
            return new MasterDataProvider(options with { Directory = directory }, provider.GetRequiredService<GameCalendar>());
        });
        services.AddHostedService<MasterDataLoader>();

        services.AddSingleton<IRequestLogProvider>(_ => new InMemoryRequestLogProvider(RequestLogCapacity));

        services.AddSingleton<IResponseSigningProvider>(provider => RsaResponseSigningProvider.FromPemFile(
            ContentPaths.Resolve(
                provider.GetRequiredService<IHostEnvironment>(),
                provider.GetRequiredService<IOptions<SigningOptions>>().Value.PrivateKeyPath)));
        services.AddHostedService<ResponseSigningKeyLoader>();

        return services;
    }
}
