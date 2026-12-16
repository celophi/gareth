using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Api.Tests.Common;

public class ConfigurableWebApplicationFactory<TEntryPoint>(ConfigurableWebApplicationFactoryOptions options)
    : WebApplicationFactory<TEntryPoint>, IConfigurableWebApplicationFactory
    where TEntryPoint : class
{
    private readonly List<Action<IServiceCollection>> _testServiceConfigurations = [];

    public void ConfigureTestServices(Action<IServiceCollection> action) => _testServiceConfigurations.Add(action);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in options.CommandLineArguments?.Invoke() ?? [])
        {
            builder.UseSetting(key, value.ToString());
        }

        builder.ConfigureTestServices(services =>
        {
            foreach (var testServiceConfiguration in _testServiceConfigurations)
            {
                testServiceConfiguration(services);
            }
        });

        builder.RemoveAllHostedServices(options.HostedServiceFilter);
    }
}
