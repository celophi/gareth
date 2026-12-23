using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gareth.Analyzers;

internal static class XunitAttributes
{
    public const string FactTypeName = "Xunit.FactAttribute";
    public const string TheoryTypeName = "Xunit.TheoryAttribute";

    private const string DisplayNameArgument = "DisplayName";

    public static AttributeData? FirstOf(IMethodSymbol method, INamedTypeSymbol attributeType) =>
        method.GetAttributes().FirstOrDefault(attribute => InheritsFrom(attribute.AttributeClass, attributeType));

    public static string? DisplayNameOf(AttributeData attribute) =>
        attribute.NamedArguments.FirstOrDefault(argument => argument.Key == DisplayNameArgument).Value.Value as string;

    public static Location? DisplayNameLocationOf(AttributeData attribute)
    {
        if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax syntax)
        {
            return null;
        }

        var argument = syntax.ArgumentList?.Arguments.FirstOrDefault(argument => argument.NameEquals?.Name.Identifier.Text == DisplayNameArgument);
        return (argument ?? (SyntaxNode)syntax).GetLocation();
    }

    private static bool InheritsFrom(INamedTypeSymbol? type, INamedTypeSymbol baseType)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                return true;
            }
        }

        return false;
    }
}
