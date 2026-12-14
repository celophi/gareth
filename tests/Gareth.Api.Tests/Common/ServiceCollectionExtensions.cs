using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gareth.Api.Tests.Common;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection ReplaceAllWithSingleton<TService>(this IServiceCollection services, TService service)
        where TService : class
    {
        services.RemoveAll<TService>();
        services.AddSingleton(service);
        return services;
    }
}
