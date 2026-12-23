using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoCommentsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0005";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Source code must not contain comments",
        messageFormat: "Remove this comment. Say it in the code, with names and types, or in a test or the docs.",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "C# and Razor files must not contain comments of any kind: line, block or XML documentation " +
            "comments in C#, and Razor or HTML comments in Razor files. Generated code is exempt.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    private static readonly string[] RazorFileSuffixes = [".razor", ".cshtml"];

    private static readonly Regex RazorComment = new(@"(?<!@)@\*.*?\*@|<!--.*?-->", RegexOptions.Singleline);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeCSharpFile);
        context.RegisterAdditionalFileAction(AnalyzeRazorFile);
    }

    private static void AnalyzeCSharpFile(SyntaxTreeAnalysisContext context)
    {
        var comments = context.Tree.GetRoot(context.CancellationToken)
            .DescendantTrivia(descendIntoTrivia: true)
            .Where(IsComment);

        foreach (var comment in comments)
        {
            var location = Location.Create(context.Tree, comment.FullSpan);

            if (GeneratedCode.IsWrittenByPeople(location))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, location));
            }
        }
    }

    private static void AnalyzeRazorFile(AdditionalFileAnalysisContext context)
    {
        var file = context.AdditionalFile;

        if (!RazorFileSuffixes.Any(suffix => file.Path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            || file.GetText(context.CancellationToken) is not { } text)
        {
            return;
        }

        foreach (Match comment in RazorComment.Matches(text.ToString()))
        {
            var span = new TextSpan(comment.Index, comment.Length);
            context.ReportDiagnostic(Diagnostic.Create(Rule, Location.Create(file.Path, span, text.Lines.GetLinePositionSpan(span))));
        }
    }

    private static bool IsComment(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.SingleLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia);
}
