using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BehavioralMocksAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0021";

    private const string MockTypeName = "Moq.Mock`1";
    private const string MockFactoryTypeName = "Moq.Mock";
    private const string MockFactoryMethodName = "Of";
    private const string ClockTypeName = "System.TimeProvider";
    private const string BehavioralNamespaceName = "Behavioral";
    private const string SharedHelpersNamespaceName = "Common";
    private const string ProvidersNamespaceName = "Providers";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Behavioral tests mock only providers and the clock",
        messageFormat: "'{0}' mocks '{1}', which isn't a provider. Behavioral tests run our services and repositories for real: mock the provider behind them instead.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A behavioral test sends a real request through the whole API, so it mocks only what is outside it: " +
            "an interface in a Providers namespace, or TimeProvider. A mocked service or repository leaves our own code " +
            "out of the test, which then passes even when that code is wrong. The helpers in the Common namespace next " +
            "to the behavioral tests follow the same rule.",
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
                startContext.RegisterSemanticModelAction(modelContext => AnalyzeFile(modelContext, mockType));
            }
        });
    }

    private static void AnalyzeFile(SemanticModelAnalysisContext context, INamedTypeSymbol mockType)
    {
        var reported = new HashSet<(SyntaxNode Member, string Mocked)>();
        var root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            if (name is IdentifierNameSyntax { IsVar: true }
                || name.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null
                || context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol is not { } symbol
                || MockedBy(symbol, mockType) is not INamedTypeSymbol { TypeKind: not TypeKind.Error } mocked
                || IsOutsideTheApi(mocked)
                || context.SemanticModel.GetEnclosingSymbol(name.SpanStart, context.CancellationToken) is not { } user
                || !IsForBehavioralTests(user))
            {
                continue;
            }

            var member = MemberNames.MemberAround(name);
            if (reported.Add((member, mocked.ToDisplayString())))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, name.GetLocation(), MemberNames.NameOf(member, user), mocked.Name));
            }
        }
    }

    private static ITypeSymbol? MockedBy(ISymbol symbol, INamedTypeSymbol mockType) =>
        symbol switch
        {
            INamedTypeSymbol type => MockedByType(type, mockType),
            IMethodSymbol { Name: MockFactoryMethodName, TypeArguments.Length: 1 } method
                when method.ContainingType.ToDisplayString() == MockFactoryTypeName => method.TypeArguments[0],
            IMethodSymbol method => MockedByType(method.ReturnType, mockType),
            _ => null,
        };

    private static ITypeSymbol? MockedByType(ITypeSymbol type, INamedTypeSymbol mockType)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, mockType))
            {
                return current.TypeArguments[0];
            }
        }

        return null;
    }

    private static bool IsOutsideTheApi(INamedTypeSymbol mocked) =>
        mocked.ToDisplayString() == ClockTypeName
        || (mocked.TypeKind == TypeKind.Interface && NamespacesAround(mocked).Any(ns => ns.Name == ProvidersNamespaceName));

    private static bool IsForBehavioralTests(ISymbol user) =>
        NamespacesAround(user).Any(ns => ns.Name == BehavioralNamespaceName || IsNextToBehavioralTests(ns));

    private static bool IsNextToBehavioralTests(INamespaceSymbol ns) =>
        ns.Name == SharedHelpersNamespaceName
        && ns.ContainingNamespace.GetNamespaceMembers().Any(sibling => sibling.Name == BehavioralNamespaceName);

    private static IEnumerable<INamespaceSymbol> NamespacesAround(ISymbol symbol)
    {
        for (var ns = symbol.ContainingNamespace; ns is { IsGlobalNamespace: false }; ns = ns.ContainingNamespace)
        {
            yield return ns;
        }
    }
}
