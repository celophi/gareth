using Microsoft.Extensions.DependencyInjection;

namespace Gareth.Api.Tests.Common;

public sealed record ConfigurableWebApplicationFactoryOptions
{
    public static readonly Func<ServiceDescriptor, bool> HostedServiceFilterRemoveAll = _ => true;
    public static readonly Func<ServiceDescriptor, bool> HostedServiceFilterRemoveNone = _ => false;

    public Func<Dictionary<string, object>>? CommandLineArguments { get; init; }

    public Func<ServiceDescriptor, bool> HostedServiceFilter { get; init; } = HostedServiceFilterRemoveNone;

    public static ConfigurableWebApplicationFactoryOptions CreateDefaultBehavioralOptions(
        Dictionary<string, object>? commandLineArguments = null) => new()
        {
            CommandLineArguments = () => commandLineArguments ?? [],
            HostedServiceFilter = HostedServiceFilterRemoveAll,
        };
}
