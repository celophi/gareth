using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OpenTheoryNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0015";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A theory's display name ends with a space, so its first argument finishes it",
        messageFormat: "Theory '{0}' must have a display name that ends with a space, such as \"... when \", so the first argument of each row finishes the sentence.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Test output shows each row of a theory as its display name followed by the row's arguments. A " +
            "display name left open, ending with a space, is finished by the first argument, so every row reads " +
            "as a sentence that says what it checks.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.GetTypeByMetadataName(XunitAttributes.TheoryTypeName) is { } theoryType)
            {
                startContext.RegisterSymbolAction(symbolContext => AnalyzeMethod(symbolContext, theoryType), SymbolKind.Method);
            }
        });
    }

    private static void AnalyzeMethod(SymbolAnalysisContext context, INamedTypeSymbol theoryType)
    {
        var method = (IMethodSymbol)context.Symbol;
        if (XunitAttributes.FirstOf(method, theoryType) is not { } theory
            || XunitAttributes.DisplayNameOf(theory) is not { Length: > 0 } displayName
            || displayName.EndsWith(" ", System.StringComparison.Ordinal)
            || XunitAttributes.DisplayNameLocationOf(theory) is not { } location
            || !GeneratedCode.IsWrittenByPeople(location))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, location, method.Name));
    }
}
