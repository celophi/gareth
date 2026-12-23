using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncMethodNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0001";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Asynchronous method names must end with 'Async'",
        messageFormat: "Method '{0}' is asynchronous, so its name must end with 'Async'. Rename it to '{0}Async'.",
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A method that is declared async, or that returns Task, Task<T>, ValueTask, ValueTask<T> or " +
            "IAsyncEnumerable<T>, must have a name that ends with 'Async'. Test methods, the program's entry point, " +
            "overrides and interface implementations are exempt, because their names are decided elsewhere.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    private static readonly string[] AsyncReturnTypeNames =
    [
        "System.Threading.Tasks.Task",
        "System.Threading.Tasks.Task`1",
        "System.Threading.Tasks.ValueTask",
        "System.Threading.Tasks.ValueTask`1",
        "System.Collections.Generic.IAsyncEnumerable`1",
    ];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            var asyncReturnTypes = AsyncReturnTypeNames
                .Select(startContext.Compilation.GetTypeByMetadataName)
                .Where(type => type is not null)
                .Cast<INamedTypeSymbol>()
                .ToImmutableHashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

            startContext.RegisterSymbolAction(
                symbolContext => AnalyzeMethod(symbolContext, asyncReturnTypes),
                SymbolKind.Method);

            startContext.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeLocalFunction(syntaxContext, asyncReturnTypes),
                SyntaxKind.LocalFunctionStatement);
        });
    }

    private static void AnalyzeMethod(SymbolAnalysisContext context, ImmutableHashSet<INamedTypeSymbol> asyncReturnTypes)
    {
        var method = (IMethodSymbol)context.Symbol;

        if (method.MethodKind != MethodKind.Ordinary
            || method.IsImplicitlyDeclared
            || !NeedsAsyncSuffix(method, asyncReturnTypes)
            || method.IsOverride
            || IsInterfaceImplementation(method)
            || TestMethods.IsTestMethod(method)
            || IsEntryPoint(method))
        {
            return;
        }

        Report(method, method.Locations.FirstOrDefault(), context.ReportDiagnostic);
    }

    private static void AnalyzeLocalFunction(SyntaxNodeAnalysisContext context, ImmutableHashSet<INamedTypeSymbol> asyncReturnTypes)
    {
        var localFunction = (LocalFunctionStatementSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(localFunction, context.CancellationToken) is IMethodSymbol method
            && NeedsAsyncSuffix(method, asyncReturnTypes))
        {
            Report(method, localFunction.Identifier.GetLocation(), context.ReportDiagnostic);
        }
    }

    private static bool NeedsAsyncSuffix(IMethodSymbol method, ImmutableHashSet<INamedTypeSymbol> asyncReturnTypes) =>
        !method.Name.EndsWith("Async", StringComparison.Ordinal)
        && (method.IsAsync
            || (method.ReturnType is INamedTypeSymbol returnType && asyncReturnTypes.Contains(returnType.OriginalDefinition)));

    private static bool IsInterfaceImplementation(IMethodSymbol method) =>
        method.ContainingType.AllInterfaces
            .SelectMany(@interface => @interface.GetMembers().OfType<IMethodSymbol>())
            .Any(interfaceMethod => SymbolEqualityComparer.Default.Equals(
                method.ContainingType.FindImplementationForInterfaceMember(interfaceMethod), method));

    private static bool IsEntryPoint(IMethodSymbol method) =>
        method.IsStatic
        && (method.Name == WellKnownMemberNames.EntryPointMethodName
            || method.Name == WellKnownMemberNames.TopLevelStatementsEntryPointMethodName);

    private static void Report(IMethodSymbol method, Location? location, Action<Diagnostic> reportDiagnostic)
    {
        if (location is not null && GeneratedCode.IsWrittenByPeople(location))
        {
            reportDiagnostic(Diagnostic.Create(Rule, location, method.Name));
        }
    }
}
