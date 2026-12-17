using Gareth.Domain.Identity;
using Gareth.Domain.Operations;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Gareth.Infrastructure.Providers.Database;
using Gareth.Infrastructure.Providers.MasterData;
using Gareth.Infrastructure.Providers.Random;
using Gareth.Infrastructure.Providers.ReceivedRequests;
using Gareth.Infrastructure.Providers.RequestLog;
using Gareth.Infrastructure.Providers.Signing;
using Gareth.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Gareth.Infrastructure;

public static class DependencyInjection
{
    public const int RequestLogCapacity = 500;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddTransient<IDeviceAccountRepository, DeviceAccountRepository>()
            .AddTransient<IPlayerRepository, PlayerRepository>()
            .AddTransient<IRequestLogRepository, RequestLogRepository>();

        services.AddSingleton<IGameDatabaseProvider>(_ => new MongoGameDatabaseProvider(
            configuration.GetConnectionString("Gareth")
                ?? throw new InvalidOperationException("Missing connection string 'Gareth'.")));
        services.AddHostedService<DatabaseInitializer>();

        services.AddSingleton<IReceivedRequestProvider, InMemoryReceivedRequestProvider>();
        services.AddSingleton<IRandomProvider, RandomProvider>();
        services.AddSingleton<IMasterDataProvider>(provider => new MasterDataProvider(
            new MasterDataOptions
            {
                Directory = ResolvePath(
                    provider.GetRequiredService<IHostEnvironment>(),
                    configuration[$"{MasterDataOptions.Section}:Directory"] ?? MasterDataOptions.DefaultDirectory),
            }));

        services.AddSingleton<IRequestLogProvider>(_ => new InMemoryRequestLogProvider(RequestLogCapacity));

        services.AddSingleton<IResponseSigningProvider>(provider => RsaResponseSigningProvider.FromPemFile(
            ResolvePath(
                provider.GetRequiredService<IHostEnvironment>(),
                configuration["Signing:PrivateKeyPath"]
                    ?? throw new InvalidOperationException("Missing configuration value 'Signing:PrivateKeyPath'."))));
        services.AddHostedService<ResponseSigningKeyLoader>();

        return services;
    }

    private static string ResolvePath(IHostEnvironment environment, string path) =>
        Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(environment.ContentRootPath, path));
}
