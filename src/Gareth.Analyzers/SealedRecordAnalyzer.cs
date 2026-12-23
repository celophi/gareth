using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SealedRecordAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0007";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Records must be sealed",
        messageFormat: "Record '{0}' must be sealed. Add the 'sealed' modifier.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Every record class must be declared 'sealed', so that its equality and 'with' expressions " +
            "only ever deal with one type. Record structs are exempt, because structs can't be inherited.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
    }

    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;

        if (!type.IsRecord || type.TypeKind != TypeKind.Class || type.IsSealed)
        {
            return;
        }

        var location = type.Locations.FirstOrDefault(GeneratedCode.IsWrittenByPeople);

        if (location is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, type.Name));
        }
    }
}
