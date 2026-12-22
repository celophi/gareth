using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Proxies;

public sealed class ConfigureForwardedHeaders(IOptions<ProxyOptions> proxyOptions) : IConfigureOptions<ForwardedHeadersOptions>
{
    public void Configure(ForwardedHeadersOptions options)
    {
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        var networks = proxyOptions.Value.Networks();
        if (networks.Count == 0)
        {
            options.ForwardedHeaders = ForwardedHeaders.None;
            return;
        }

        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        foreach (var network in networks)
        {
            options.KnownIPNetworks.Add(network);
        }
    }
}
