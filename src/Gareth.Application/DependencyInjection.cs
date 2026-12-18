using Gareth.Application.Equipments;
using Gareth.Application.Identity;
using Gareth.Application.Inventories;
using Gareth.Application.Lotteries;
using Gareth.Application.ManaBoards;
using Gareth.Application.Operations;
using Gareth.Application.Players;
using Gareth.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services
            .AddDomain()
            .AddTransient<IIdentityService, IdentityService>()
            .AddTransient<IPlayerService, PlayerService>()
            .AddTransient<IEquipmentService, EquipmentService>()
            .AddTransient<IItemService, ItemService>()
            .AddTransient<IManaBoardService, ManaBoardService>()
            .AddTransient<ILotteryService, LotteryService>()
            .AddTransient<IAccountOverviewService, AccountOverviewService>()
            .AddTransient<IRequestLogService, RequestLogService>();
}
