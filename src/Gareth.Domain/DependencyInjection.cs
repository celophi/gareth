using Gareth.Domain.Equipments;
using Gareth.Domain.Identity;
using Gareth.Domain.Inventories;
using Gareth.Domain.Lotteries;
using Gareth.Domain.ManaBoards;
using Gareth.Domain.Operations;
using Gareth.Domain.Players;
using Gareth.Domain.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gareth.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services
            .AddTransient<IIdentityService, IdentityService>()
            .AddTransient<IPlayerService, PlayerService>()
            .AddTransient<IEquipmentLotteryService, EquipmentLotteryService>()
            .AddTransient<IEquipmentSubOptionService, EquipmentSubOptionService>()
            .AddTransient<IEquipmentService, EquipmentService>()
            .AddTransient<IItemService, ItemService>()
            .AddTransient<IManaBoardService, ManaBoardService>()
            .AddTransient<ILotteryService, LotteryService>()
            .AddTransient<IAccountOverviewService, AccountOverviewService>()
            .AddTransient<IRequestLogService, RequestLogService>();

        services.AddSingleton<IGuidProvider, GuidProvider>();
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
