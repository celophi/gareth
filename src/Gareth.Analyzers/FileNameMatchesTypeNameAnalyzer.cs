using System;
using System.Collections.Immutable;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FileNameMatchesTypeNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0003";

    private const string CSharpExtension = ".cs";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A file must be named after its top-level type",
        messageFormat: "Type '{0}' must be in a file named '{1}', not '{2}'. Rename the file to '{1}'.",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A file's name must be the name of its top-level type, matching case. A generic type's file name " +
            "lists its type parameters in braces, such as 'Result{T}.cs'. A partial type may also be split across files " +
            "named after it followed by a dot, such as 'Book.Validation.cs' or 'Counter.razor.cs'.",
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
        var fileName = Path.GetFileName(context.Tree.FilePath);
        if (!fileName.EndsWith(CSharpExtension, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var types = TopLevelTypes.In(context.Tree.GetRoot(context.CancellationToken));
        if (types.Count == 0)
        {
            return;
        }

        var type = types[0];
        var expectedName = ExpectedFileNameWithoutExtension(type);
        var actualName = fileName.Substring(0, fileName.Length - CSharpExtension.Length);

        if (actualName == expectedName
            || (TopLevelTypes.IsPartial(type) && actualName.StartsWith(expectedName + ".", StringComparison.Ordinal)))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            TopLevelTypes.Identifier(type).GetLocation(),
            TopLevelTypes.DisplayName(type),
            expectedName + CSharpExtension,
            fileName));
    }

    private static string ExpectedFileNameWithoutExtension(MemberDeclarationSyntax type)
    {
        var typeParameters = TopLevelTypes.TypeParameterNames(type);
        var name = TopLevelTypes.Identifier(type).ValueText;

        return typeParameters.Count == 0 ? name : $"{name}{{{string.Join(",", typeParameters)}}}";
    }
}
