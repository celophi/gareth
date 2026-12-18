using Gareth.Domain.Equipments;
using Gareth.Domain.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gareth.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services
            .AddTransient<IEquipmentLotteryService, EquipmentLotteryService>()
            .AddTransient<IEquipmentSubOptionService, EquipmentSubOptionService>();

        services.AddSingleton<IGuidProvider, GuidProvider>();
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
