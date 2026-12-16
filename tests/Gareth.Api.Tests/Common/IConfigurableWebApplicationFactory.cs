using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Api.Tests.Common;

public interface IConfigurableWebApplicationFactory
{
    void ConfigureTestServices(Action<IServiceCollection> action);
}
