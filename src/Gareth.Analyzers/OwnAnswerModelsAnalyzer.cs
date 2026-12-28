using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OwnAnswerModelsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0031";

    private const string ApiNamespaceName = "Api";
    private const string SharedNamespaceName = "Shared";
    private const string TestModelsNamespaceName = "TestModels";
    private const string UnitNamespaceName = "Unit";
    private const string ViewModelSuffix = "ViewModel";
    private const string TestClassSuffix = "Tests";
    private const string JsonElementTypeName = "System.Text.Json.JsonElement";
    private const string JsonNodesNamespaceName = "System.Text.Json.Nodes";

    private static readonly ImmutableHashSet<string> AnswerTypeNames =
        ImmutableHashSet.Create("System.Net.Http.HttpResponseMessage", "System.Net.Http.HttpContent");

    private static readonly ImmutableHashSet<string> FieldReadingMethodNames =
        ImmutableHashSet.Create("GetProperty", "TryGetProperty");

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Tests read answers into their own models",
        messageFormat: "'{0}' {1}. Read the answer into a model of the tests' own, in TestModels, so the test fails when the server's answer changes.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A test that reads an answer with the server's own view model checks the server against itself: rename a " +
            "field and both sides change, so the test passes while the game breaks. The tests have their own models in " +
            "TestModels, which use none of the server's types. A unit test named after a view model may use that view model.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (TestMethods.IsTestFrameworkReferencedBy(startContext.Compilation))
            {
                startContext.RegisterSemanticModelAction(AnalyzeFile);
            }
        });
    }

    private static void AnalyzeFile(SemanticModelAnalysisContext context)
    {
        var reported = new HashSet<(SyntaxNode Member, string Problem)>();
        var root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            if (name is IdentifierNameSyntax { IsVar: true }
                || name.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null
                || context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol is not { } symbol
                || context.SemanticModel.GetEnclosingSymbol(name.SpanStart, context.CancellationToken) is not { } user
                || ProblemWith(symbol, user) is not { } problem)
            {
                continue;
            }

            var member = MemberNames.MemberAround(name);
            if (reported.Add((member, problem)))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, name.GetLocation(), MemberNames.NameOf(member, user), problem));
            }
        }
    }

    private static string? ProblemWith(ISymbol symbol, ISymbol user)
    {
        if (TypesUsedBy(symbol).FirstOrDefault(type => IsServerType(type, user) && IsOffLimits(type, user)) is { } used)
        {
            return $"uses the server's '{used.Name}'";
        }

        if (symbol is not IMethodSymbol method || !Namespaces.IsInside(user, ApiNamespaceName))
        {
            return null;
        }

        if (IsAnswerRead(method)
            && method.TypeArguments.SelectMany(TypesIn).FirstOrDefault(type => IsServerType(type, user) || IsJsonNode(type)) is { } read)
        {
            return $"reads an answer into '{read.Name}'";
        }

        return FieldReadingMethodNames.Contains(method.Name) && method.ContainingType?.ToDisplayString() == JsonElementTypeName
            ? $"picks a field out of raw JSON with '{method.Name}'"
            : null;
    }

    private static IEnumerable<INamedTypeSymbol> TypesUsedBy(ISymbol symbol) =>
        symbol switch
        {
            INamedTypeSymbol type => TypesIn(type),
            IMethodSymbol method => TypesIn(method.ReturnType),
            IPropertySymbol property => TypesIn(property.Type),
            IFieldSymbol field => TypesIn(field.Type),
            _ => [],
        };

    private static IEnumerable<INamedTypeSymbol> TypesIn(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => TypesIn(array.ElementType),
            INamedTypeSymbol named => named.TypeArguments.SelectMany(TypesIn).Prepend(named),
            _ => [],
        };

    private static bool IsServerType(INamedTypeSymbol type, ISymbol user) =>
        !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, user.ContainingAssembly)
        && Namespaces.RootOf(type) is { } root
        && Namespaces.IsInside(user, root);

    private static bool IsOffLimits(INamedTypeSymbol type, ISymbol user) =>
        Namespaces.IsInside(user, TestModelsNamespaceName)
        || (IsViewModel(type) && !IsUnitTestOf(type, user))
        || (IsSharedContract(type) && Namespaces.IsInside(user, ApiNamespaceName));

    private static bool IsViewModel(INamedTypeSymbol type) =>
        type.Name.EndsWith(ViewModelSuffix, StringComparison.Ordinal) && Namespaces.IsInside(type, ApiNamespaceName);

    private static bool IsSharedContract(INamedTypeSymbol type) =>
        !type.IsStatic && type.ContainingNamespace.Name == SharedNamespaceName;

    private static bool IsUnitTestOf(INamedTypeSymbol viewModel, ISymbol user) =>
        Namespaces.IsInside(user, UnitNamespaceName)
        && (user as INamedTypeSymbol ?? user.ContainingType)?.Name == viewModel.Name + TestClassSuffix;

    private static bool IsAnswerRead(IMethodSymbol method) =>
        (method.ReducedFrom ?? method).Parameters.Select(parameter => parameter.Type)
            .Prepend(method.ContainingType)
            .Any(type => type is not null && AnswerTypeNames.Contains(type.ToDisplayString()));

    private static bool IsJsonNode(INamedTypeSymbol type) =>
        type.ContainingNamespace?.ToDisplayString() == JsonNodesNamespaceName;
}
