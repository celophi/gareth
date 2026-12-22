using System.Net;
using Microsoft.Extensions.Options;

namespace Gareth.Api.Proxies;

public sealed class ProxyOptionsValidator : IValidateOptions<ProxyOptions>
{
    public ValidateOptionsResult Validate(string? name, ProxyOptions options)
    {
        var unreadable = (options.TrustedNetworks ?? string.Empty)
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(network => !IPNetwork.TryParse(network, out _))
            .ToList();

        return unreadable.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"Set {ProxyOptions.Section}:{nameof(ProxyOptions.TrustedNetworks)} to networks such as 172.16.0.0/12, separated by commas. "
                + $"These are not networks: {string.Join(", ", unreadable)}.");
    }
}
