using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Gareth.Api.Tests.Common;

public static class WebHostBuilderExtensions
{
    public static IWebHostBuilder RemoveAllHostedServices(this IWebHostBuilder webHostBuilder, Func<ServiceDescriptor, bool> removeFilter)
    {
        webHostBuilder.ConfigureTestServices(services =>
        {
            services
                .Where(descriptor => descriptor.ServiceType == typeof(IHostedService) && removeFilter(descriptor))
                .ToList()
                .ForEach(descriptor => services.Remove(descriptor));
        });

        return webHostBuilder;
    }
}
