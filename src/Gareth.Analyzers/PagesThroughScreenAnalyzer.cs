using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PagesThroughScreenAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0027";

    private const string BunitName = "Bunit";
    private const string HtmlNamespace = "AngleSharp";
    private const string RenderedComponentName = "IRenderedComponent";
    private const string ScreensNamespaceName = "Screens";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Dashboard tests use a page the way a person does",
        messageFormat: "'{0}' uses '{1}', which nobody using the page can. Go through Screen, and find things by what a " +
            "person sees: a heading, a label, a button, a link or a table row.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A test that looks up a CSS class, an id or a tag breaks when the page is restyled, and passes when " +
            "a label or a button's name is missing. Only the Screens namespace touches a rendered component or its " +
            "HTML, and not even that uses a CSS selector. Tests use Screen, which offers what a person can see and do.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.ReferencedAssemblyNames.Any(assembly => assembly.Name.Equals(BunitName, StringComparison.OrdinalIgnoreCase)))
            {
                startContext.RegisterSemanticModelAction(AnalyzeFile);
            }
        });
    }

    private static void AnalyzeFile(SemanticModelAnalysisContext context)
    {
        var reportedMembers = new HashSet<SyntaxNode>();
        var root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            if (name is IdentifierNameSyntax { IsVar: true }
                || name.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null
                || context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol is not { } symbol
                || context.SemanticModel.GetEnclosingSymbol(name.SpanStart, context.CancellationToken) is not { } user
                || !(Namespaces.IsInside(user, ScreensNamespaceName) ? IsStyleLookup(symbol) : UsesPageInternals(name, symbol)))
            {
                continue;
            }

            var member = MemberNames.MemberAround(name);
            if (reportedMembers.Add(member))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, name.GetLocation(), MemberNames.NameOf(member, user), name.Identifier.Text));
            }
        }
    }

    private static bool UsesPageInternals(SimpleNameSyntax name, ISymbol symbol) =>
        name is GenericNameSyntax && symbol is INamedTypeSymbol type ? IsPageType(type) : TypesOf(symbol).Any(MentionsPageType);

    private static IEnumerable<ITypeSymbol?> TypesOf(ISymbol symbol) =>
        symbol switch
        {
            ITypeSymbol type => [type],
            IMethodSymbol method => [method.ContainingType, method.ReturnType, .. (method.ReducedFrom ?? method).Parameters.Select(parameter => parameter.Type)],
            IPropertySymbol property => [property.ContainingType, property.Type],
            IFieldSymbol field => [field.ContainingType, field.Type],
            ILocalSymbol local => [local.Type],
            IParameterSymbol parameter => [parameter.Type],
            _ => [],
        };

    private static bool MentionsPageType(ITypeSymbol? type) =>
        type switch
        {
            IArrayTypeSymbol array => MentionsPageType(array.ElementType),
            INamedTypeSymbol named => IsPageType(named) || named.TypeArguments.Any(MentionsPageType),
            _ => false,
        };

    private static bool IsPageType(INamedTypeSymbol type) =>
        Namespaces.RootOf(type) switch
        {
            HtmlNamespace => true,
            BunitName => type.Name == RenderedComponentName,
            _ => false,
        };

    private static bool IsStyleLookup(ISymbol symbol) =>
        Namespaces.RootOf(symbol.ContainingType) is HtmlNamespace or BunitName
        && symbol switch
        {
            IMethodSymbol method => method.Parameters.Any(parameter => parameter.Type.SpecialType == SpecialType.System_String && IsStyleName(parameter.Name)),
            IPropertySymbol property => IsStyleName(property.Name),
            _ => false,
        };

    private static bool IsStyleName(string name) =>
        name.EndsWith("selector", StringComparison.OrdinalIgnoreCase)
        || name.EndsWith("selectors", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("class", StringComparison.OrdinalIgnoreCase);
}
