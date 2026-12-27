using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers;

internal static class Namespaces
{
    public static string? RootOf(ITypeSymbol? type)
    {
        var ns = type?.ContainingNamespace;
        while (ns is { ContainingNamespace.IsGlobalNamespace: false })
        {
            ns = ns.ContainingNamespace;
        }

        return ns is { IsGlobalNamespace: false } ? ns.Name : null;
    }

    public static bool IsInside(ISymbol symbol, string namespaceName)
    {
        for (var ns = symbol.ContainingNamespace; ns is { IsGlobalNamespace: false }; ns = ns.ContainingNamespace)
        {
            if (ns.Name == namespaceName)
            {
                return true;
            }
        }

        return false;
    }
}
