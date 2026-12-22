using System.Net;

namespace Gareth.Api.Proxies;

public sealed record ProxyOptions
{
    public const string Section = "Proxy";

    public string? TrustedNetworks { get; init; }

    public IReadOnlyList<IPNetwork> Networks() =>
        [.. (TrustedNetworks ?? string.Empty)
            .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(IPNetwork.Parse)];
}
