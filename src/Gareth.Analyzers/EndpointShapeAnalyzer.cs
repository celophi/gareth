using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EndpointShapeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0023";

    private const string ApplicationAssemblyName = "Gareth.Application";
    private const string ServiceSuffix = "Service";
    private const string MappingNamespace = "Microsoft.AspNetCore.Builder";
    private const string HttpNamespace = "Microsoft.AspNetCore.Http";
    private const string OptionsNamespace = "Microsoft.Extensions.Options";
    private const string OptionsPrefix = "IOptions";
    private const string ContainerNamespace = "Microsoft.Extensions.DependencyInjection";
    private const string RequestServices = "RequestServices";

    private static readonly ImmutableHashSet<SyntaxKind> Statements = ImmutableHashSet.Create(
        SyntaxKind.Block,
        SyntaxKind.LocalDeclarationStatement,
        SyntaxKind.ExpressionStatement,
        SyntaxKind.ReturnStatement);

    private static readonly ImmutableHashSet<SyntaxKind> Decisions = ImmutableHashSet.Create(
        SyntaxKind.ConditionalExpression,
        SyntaxKind.SwitchExpression,
        SyntaxKind.IsExpression,
        SyntaxKind.IsPatternExpression,
        SyntaxKind.EqualsExpression,
        SyntaxKind.NotEqualsExpression,
        SyntaxKind.LessThanExpression,
        SyntaxKind.LessThanOrEqualExpression,
        SyntaxKind.GreaterThanExpression,
        SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.LogicalAndExpression,
        SyntaxKind.LogicalOrExpression,
        SyntaxKind.LogicalNotExpression);

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "An endpoint calls one service and returns a view model",
        messageFormat: "'{0}' {1}. An endpoint takes the request, calls one application service once, and returns a view model of what it gets.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An endpoint is any method or lambda given to MapGet, MapPost and the like. It takes the request, settings " +
            "and one application service. It calls that service at most once and returns a view model of the result. It doesn't " +
            "branch, compare, loop, refuse part way, look up services or pass its work to a helper: the service gathers, the domain " +
            "decides, and a request or response type does the converting. An endpoint whose whole body refuses the request with a " +
            "GameException is fine. Test projects are exempt.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            var compilation = startContext.Compilation;
            if (TestMethods.IsTestFrameworkReferencedBy(compilation)
                || !compilation.ReferencedAssemblyNames.Any(assembly => assembly.Name == ApplicationAssemblyName))
            {
                return;
            }

            var checkedMethods = new ConcurrentDictionary<ISymbol, bool>(SymbolEqualityComparer.Default);
            startContext.RegisterOperationAction(
                operationContext => AnalyzeMapping(operationContext, checkedMethods), OperationKind.Invocation);
        });
    }

    private static void AnalyzeMapping(OperationAnalysisContext context, ConcurrentDictionary<ISymbol, bool> checkedMethods)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (!IsIn(invocation.TargetMethod, MappingNamespace))
        {
            return;
        }

        foreach (var argument in invocation.Arguments.Where(argument => IsHandler(argument.Parameter?.Type)))
        {
            var (method, body) = HandlerOf(argument.Value);
            if (method is not null && !checkedMethods.TryAdd(method, true))
            {
                continue;
            }

            var problems = method is null || body is null || body.SyntaxTree != invocation.Syntax.SyntaxTree
                ? new[] { (argument.Syntax, "isn't a method or lambda in the file that maps its route") }
                : ProblemsOf(method, body, invocation.SemanticModel!);
            var name = method is { MethodKind: MethodKind.Ordinary } ? method.Name : invocation.TargetMethod.Name + " lambda";
            foreach (var (node, problem) in problems.GroupBy(problem => problem.Item2).Select(group => group.First()))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, node.GetLocation(), name, problem));
            }
        }
    }

    private static IEnumerable<(SyntaxNode Node, string Problem)> ProblemsOf(IMethodSymbol method, SyntaxNode body, SemanticModel model)
    {
        foreach (var problem in ParameterProblemsOf(method, body))
        {
            yield return problem;
        }

        if (OnlyRefuses(body))
        {
            yield break;
        }

        var serviceCalls = 0;
        foreach (var node in body.DescendantNodes())
        {
            if (ShapeProblemOf(node) is { } shapeProblem)
            {
                yield return (node, shapeProblem);
            }

            if (node is not SimpleNameSyntax name || model.GetSymbolInfo(name).Symbol is not { } symbol)
            {
                continue;
            }

            if (IsService(symbol.ContainingType))
            {
                serviceCalls++;
                if (symbol is IMethodSymbol && !IsInvoked(name))
                {
                    yield return (name, $"passes '{symbol.Name}' on instead of calling it");
                }
                else if (IsRepeated(name, body))
                {
                    yield return (name, $"calls '{symbol.Name}' once for each item");
                }
                else if (serviceCalls > 1)
                {
                    yield return (name, "calls services more than once");
                }
            }
            else if (symbol is IParameterSymbol or ILocalSymbol && IsService(TypeOf(symbol)) && !IsCalledOn(name))
            {
                yield return (name, $"passes '{symbol.Name}' on instead of calling it");
            }
            else if (symbol is IMethodSymbol helper && SymbolEqualityComparer.Default.Equals(helper.ContainingType, method.ContainingType))
            {
                yield return (name, $"passes its work to '{helper.Name}'");
            }
            else if (symbol.Name == RequestServices || (symbol is IMethodSymbol && IsIn(symbol, ContainerNamespace)))
            {
                yield return (name, "looks up its own services");
            }
        }
    }

    private static IEnumerable<(SyntaxNode Node, string Problem)> ParameterProblemsOf(IMethodSymbol method, SyntaxNode body)
    {
        var services = 0;
        foreach (var parameter in method.Parameters)
        {
            var node = parameter.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() ?? body;
            if (IsService(parameter.Type))
            {
                services++;
                if (services > 1)
                {
                    yield return (node, "takes more than one service");
                }
            }
            else if (!IsRequestOrSetting(parameter.Type))
            {
                yield return (node, $"takes '{parameter.Type.Name}', which isn't the request, a setting or an application service");
            }
        }
    }

    private static string? ShapeProblemOf(SyntaxNode node)
    {
        var kind = node.Kind();
        if (node is ThrowStatementSyntax or ThrowExpressionSyntax)
        {
            return "refuses the request part way through";
        }

        if (node is StatementSyntax && !Statements.Contains(kind))
        {
            return $"has a '{node.GetFirstToken().Text}' statement";
        }

        return Decisions.Contains(kind) ? $"decides something with '{OperatorOf(node)}'" : null;
    }

    private static string OperatorOf(SyntaxNode node) => node switch
    {
        ConditionalExpressionSyntax => "? :",
        SwitchExpressionSyntax switchExpression => switchExpression.SwitchKeyword.Text,
        IsPatternExpressionSyntax pattern => pattern.IsKeyword.Text,
        BinaryExpressionSyntax binary => binary.OperatorToken.Text,
        _ => node.GetFirstToken().Text,
    };

    private static bool OnlyRefuses(SyntaxNode body) => BodyOf(body) switch
    {
        ThrowExpressionSyntax => true,
        BlockSyntax { Statements: { Count: 1 } statements } => statements[0] is ThrowStatementSyntax,
        _ => false,
    };

    private static SyntaxNode? BodyOf(SyntaxNode declaration) => declaration switch
    {
        MethodDeclarationSyntax method => method.ExpressionBody?.Expression ?? (SyntaxNode?)method.Body,
        LocalFunctionStatementSyntax function => function.ExpressionBody?.Expression ?? (SyntaxNode?)function.Body,
        AnonymousFunctionExpressionSyntax lambda => lambda.Body,
        _ => null,
    };

    private static (IMethodSymbol? Method, SyntaxNode? Body) HandlerOf(IOperation value)
    {
        while (true)
        {
            switch (value)
            {
                case IConversionOperation conversion:
                    value = conversion.Operand;
                    break;
                case IDelegateCreationOperation creation:
                    value = creation.Target;
                    break;
                case IAnonymousFunctionOperation lambda:
                    return (lambda.Symbol, lambda.Syntax);
                case IMethodReferenceOperation reference:
                    return (reference.Method, reference.Method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax());
                default:
                    return (null, null);
            }
        }
    }

    private static bool IsHandler(ITypeSymbol? type) =>
        type is { SpecialType: SpecialType.System_Delegate }
        || (type is { Name: "RequestDelegate" } && IsIn(type, HttpNamespace));

    private static bool IsService(ITypeSymbol? type) =>
        type is { TypeKind: TypeKind.Interface }
        && type.ContainingAssembly?.Name == ApplicationAssemblyName
        && type.Name.EndsWith(ServiceSuffix, StringComparison.Ordinal);

    private static bool IsRequestOrSetting(ITypeSymbol type) =>
        type.IsValueType
        || type.IsRecord
        || type.SpecialType == SpecialType.System_String
        || type is IArrayTypeSymbol
        || IsIn(type, HttpNamespace)
        || (type.Name.StartsWith(OptionsPrefix, StringComparison.Ordinal) && IsIn(type, OptionsNamespace));

    private static ITypeSymbol? TypeOf(ISymbol symbol) => symbol switch
    {
        IParameterSymbol parameter => parameter.Type,
        ILocalSymbol local => local.Type,
        _ => null,
    };

    private static bool IsRepeated(SyntaxNode node, SyntaxNode body) =>
        node.Ancestors().TakeWhile(ancestor => ancestor != body).Any(ancestor => ancestor is AnonymousFunctionExpressionSyntax);

    private static bool IsInvoked(SyntaxNode name) =>
        (name.Parent is MemberAccessExpressionSyntax or MemberBindingExpressionSyntax ? name.Parent : name).Parent is InvocationExpressionSyntax invocation
        && invocation.Expression.Span.End == name.Span.End;

    private static bool IsCalledOn(SyntaxNode name) => name.Parent switch
    {
        MemberAccessExpressionSyntax access => access.Expression == name,
        ConditionalAccessExpressionSyntax access => access.Expression == name,
        _ => false,
    };

    private static bool IsIn(ISymbol symbol, string namespaceName) => symbol.ContainingNamespace?.ToDisplayString() == namespaceName;
}
