using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers;

internal sealed class ConfigurationTypes(
    INamedTypeSymbol configuration,
    INamedTypeSymbol? section,
    INamedTypeSymbol? binder,
    INamedTypeSymbol? extensions)
{
    public INamedTypeSymbol Configuration { get; } = configuration;

    public INamedTypeSymbol? Section { get; } = section;

    public INamedTypeSymbol? Binder { get; } = binder;

    public INamedTypeSymbol? Extensions { get; } = extensions;
}
