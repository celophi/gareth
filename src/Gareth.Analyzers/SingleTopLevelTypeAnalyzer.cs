using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SingleTopLevelTypeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0002";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A file may contain only one top-level type",
        messageFormat: "File '{0}' already contains the top-level type '{1}'. Move '{2}' to a file of its own.",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each class, record, struct, interface, enum or delegate that isn't nested in another type must be " +
            "in a file of its own. Nested types and file-local types (declared with the 'file' modifier) are exempt. " +
            "Generic types are separate types, so 'Result' and 'Result<T>' go in separate files.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeFile);
    }

    private static void AnalyzeFile(SyntaxTreeAnalysisContext context)
    {
        var types = TopLevelTypes.In(context.Tree.GetRoot(context.CancellationToken));

        if (types.Count < 2)
        {
            return;
        }

        var fileName = Path.GetFileName(context.Tree.FilePath);
        var firstType = TopLevelTypes.DisplayName(types[0]);

        foreach (var extraType in types.Skip(1))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                TopLevelTypes.Identifier(extraType).GetLocation(),
                fileName,
                firstType,
                TopLevelTypes.DisplayName(extraType)));
        }
    }
}
