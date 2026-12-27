using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CleanMarkupAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0029";

    private const string MarkupTypeName = "Microsoft.AspNetCore.Components.MarkupString";
    private const string BuilderTypeName = "Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder";
    private const string AddMarkupMethodName = "AddMarkupContent";
    private const string CleanTypeName = "CleanHtml";
    private const string NoticePageTypeName = "Gareth.Api.Web.NoticePage";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Only the notice page shows raw HTML",
        messageFormat: "'{0}' is shown as raw HTML. Show it as text, inside tags written in the Razor file. Only NoticePage may show raw HTML, from the Value of a CleanHtml.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "MarkupString switches off the protection Razor gives text, so a script in it would run. The one " +
            "page that needs it is NoticePage, because operators write notices as HTML, and it only takes the Value of a " +
            "CleanHtml, which can't be made without cleaning. Test projects are exempt.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (!TestMethods.IsTestFrameworkReferencedBy(startContext.Compilation))
            {
                startContext.RegisterOperationAction(
                    Analyze, OperationKind.Conversion, OperationKind.ObjectCreation, OperationKind.Invocation);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context)
    {
        if (RawHtmlOf(context.Operation) is { } html
            && !(IsOnNoticePage(context.ContainingSymbol) && IsCleaned(html))
            && GeneratedCode.IsWrittenByPeople(html.Syntax.GetLocation()))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, html.Syntax.GetLocation(), html.Syntax.ToString()));
        }
    }

    private static IOperation? RawHtmlOf(IOperation operation) =>
        operation switch
        {
            IConversionOperation { OperatorMethod.ContainingType: { } type } conversion when IsNamed(type, MarkupTypeName) => conversion.Operand,
            IObjectCreationOperation { Type: { } type, Arguments.Length: 1 } creation when IsNamed(type, MarkupTypeName) => creation.Arguments[0].Value,
            IInvocationOperation { TargetMethod: { Name: AddMarkupMethodName } method } invocation when IsNamed(method.ContainingType, BuilderTypeName) =>
                invocation.Arguments.Last().Value,
            _ => null,
        };

    private static bool IsOnNoticePage(ISymbol user) => user.ContainingType is { } type && IsNamed(type, NoticePageTypeName);

    private static bool IsCleaned(IOperation html) => html is IPropertyReferenceOperation { Property.ContainingType.Name: CleanTypeName };

    private static bool IsNamed(ITypeSymbol type, string name) => type.ToDisplayString() == name;
}
