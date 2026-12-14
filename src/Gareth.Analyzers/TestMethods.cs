using System.Linq;
using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers;

internal static class TestMethods
{
    private static readonly string[] TestAttributeNames =
    [
        "Xunit.FactAttribute",
        "NUnit.Framework.TestAttribute",
        "NUnit.Framework.TestCaseAttribute",
        "NUnit.Framework.TestCaseSourceAttribute",
        "Microsoft.VisualStudio.TestTools.UnitTesting.TestMethodAttribute",
    ];

    public static bool IsTestFrameworkReferencedBy(Compilation compilation) =>
        TestAttributeNames.Any(name => compilation.GetTypeByMetadataName(name) is not null);

    public static bool IsTestMethod(IMethodSymbol method) =>
        method.GetAttributes().Any(attribute => InheritsFromTestAttribute(attribute.AttributeClass));

    private static bool InheritsFromTestAttribute(INamedTypeSymbol? attributeClass)
    {
        for (var type = attributeClass; type is not null; type = type.BaseType)
        {
            if (TestAttributeNames.Contains(type.ToDisplayString()))
            {
                return true;
            }
        }

        return false;
    }
}
