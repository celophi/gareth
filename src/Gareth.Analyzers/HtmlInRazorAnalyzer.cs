using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HtmlInRazorAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0028";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "HTML is written in Razor files",
        messageFormat: "'{0}' writes HTML in a C# string. Write it in a .razor file, which makes the text you put in it " +
            "safe and checks that every tag is closed.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "HTML put together from C# strings has to have every value made safe by hand, and nothing notices a " +
            "tag that's never closed. A Razor component does both, and an endpoint can return one with " +
            "RazorComponentResult. Tests may hold HTML, because they check it.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    private static readonly Regex Html = new(
        @"<!doctype\s+html|text/html|(?<!\?)</?(html|head|body|meta|link|main|header|footer|nav|section|article|aside|div|span|p|h[1-6]|ul|ol|li|dl|dt|dd|table|thead|tbody|tr|th|td|form|input|select|option|textarea|button|label|img|br|hr|b|i|em|strong|pre|iframe)(\s[^<>]*)?/?>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (!TestMethods.IsTestFrameworkReferencedBy(startContext.Compilation))
            {
                startContext.RegisterSemanticModelAction(AnalyzeFile);
            }
        });
    }

    private static void AnalyzeFile(SemanticModelAnalysisContext context)
    {
        var reportedMembers = new HashSet<SyntaxNode>();
        var root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var text in root.DescendantTokens().Where(IsText))
        {
            if (text.Parent is not { } node
                || !Html.IsMatch(text.ValueText)
                || context.SemanticModel.GetEnclosingSymbol(text.SpanStart, context.CancellationToken) is not { } writer)
            {
                continue;
            }

            var member = MemberNames.MemberAround(node);
            if (reportedMembers.Add(member))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, text.GetLocation(), MemberNames.NameOf(member, writer)));
            }
        }
    }

    private static bool IsText(SyntaxToken token) =>
        token.Kind() is SyntaxKind.StringLiteralToken
            or SyntaxKind.SingleLineRawStringLiteralToken
            or SyntaxKind.MultiLineRawStringLiteralToken
            or SyntaxKind.Utf8StringLiteralToken
            or SyntaxKind.Utf8SingleLineRawStringLiteralToken
            or SyntaxKind.Utf8MultiLineRawStringLiteralToken
            or SyntaxKind.InterpolatedStringTextToken;
}
