using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MockFieldNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0013";

    private const string MockTypeName = "Moq.Mock`1";
    private const string Suffix = "Mock";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A field that holds a mock ends in Mock",
        messageFormat: "Field '{0}' holds a mock. Name it '{1}', so its name ends in Mock.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A field of type Mock<T> is named after what it mocks, with the suffix Mock, such as " +
            "_gameDatabaseProviderMock. Then a test reads the same way in every specification, and a mock is never " +
            "mistaken for the real thing.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.GetTypeByMetadataName(MockTypeName) is { } mockType)
            {
                startContext.RegisterSymbolAction(symbolContext => AnalyzeField(symbolContext, mockType), SymbolKind.Field);
            }
        });
    }

    private static void AnalyzeField(SymbolAnalysisContext context, INamedTypeSymbol mockType)
    {
        var field = (IFieldSymbol)context.Symbol;
        if (field.IsImplicitlyDeclared
            || field.Name.EndsWith(Suffix, System.StringComparison.Ordinal)
            || !IsMock(field.Type, mockType)
            || field.Locations.Length == 0
            || !GeneratedCode.IsWrittenByPeople(field.Locations[0]))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, field.Locations[0], field.Name, field.Name + Suffix));
    }

    private static bool IsMock(ITypeSymbol type, INamedTypeSymbol mockType)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, mockType))
            {
                return true;
            }
        }

        return false;
    }
}
