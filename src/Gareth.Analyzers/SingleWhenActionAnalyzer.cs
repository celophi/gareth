using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SingleWhenActionAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0014";

    private const string LoopMessage =
        "A When step can't loop. Make the earlier calls in a Given step, and the call under test once in the When step.";

    private const string SecondCallMessage =
        "A When step calls the code under test once. Move the calls before this one into Given steps, or split the test.";

    private static readonly string[] FrameworkAssemblyPrefixes = ["System", "Microsoft.", "mscorlib", "netstandard"];

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A When step calls the code under test once, without loops",
        messageFormat: "{0}",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The When step is the one action a test checks. Earlier actions that set the scene, such as " +
            "requests already sent, belong in Given steps, which may loop. In an asynchronous test each awaited " +
            "call is an action; in a synchronous test each call into code other than .NET's is. A lambda kept to " +
            "run in a Then step is an action too.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.GetTypeByMetadataName(TestSteps.StepsTypeName) is { } stepsType)
            {
                startContext.RegisterSyntaxNodeAction(
                    nodeContext => AnalyzeTestMethod(nodeContext, stepsType),
                    SyntaxKind.MethodDeclaration);
            }
        });
    }

    private static void AnalyzeTestMethod(SyntaxNodeAnalysisContext context, INamedTypeSymbol stepsType)
    {
        var methodSyntax = (MethodDeclarationSyntax)context.Node;
        if (methodSyntax.Body is not { } body
            || context.SemanticModel.GetDeclaredSymbol(methodSyntax, context.CancellationToken) is not { } method
            || !TestMethods.IsTestMethod(method))
        {
            return;
        }

        var actions = 0;
        foreach (var statement in TestSteps.CodeOfWhen(body, context.SemanticModel, stepsType, context.CancellationToken))
        {
            if (statement is ForStatementSyntax or ForEachStatementSyntax or ForEachVariableStatementSyntax or WhileStatementSyntax or DoStatementSyntax)
            {
                Report(context, statement.GetFirstToken().GetLocation(), LoopMessage);
                continue;
            }

            if (IsAction(statement, method.IsAsync, context.SemanticModel, context) && ++actions > 1)
            {
                Report(context, statement.GetLocation(), SecondCallMessage);
            }
        }
    }

    private static bool IsAction(StatementSyntax statement, bool isAsync, SemanticModel semanticModel, SyntaxNodeAnalysisContext context)
    {
        IEnumerable<ExpressionSyntax> expressions = statement switch
        {
            ExpressionStatementSyntax expressionStatement => [expressionStatement.Expression],
            LocalDeclarationStatementSyntax declaration => declaration.Declaration.Variables
                .Select(variable => variable.Initializer?.Value)
                .OfType<ExpressionSyntax>(),
            _ => [],
        };

        return expressions.Any(expression => IsActionExpression(expression, isAsync, semanticModel, context));
    }

    private static bool IsActionExpression(ExpressionSyntax expression, bool isAsync, SemanticModel semanticModel, SyntaxNodeAnalysisContext context)
    {
        var awaited = false;
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    continue;
                case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = postfix.Operand;
                    continue;
                case CastExpressionSyntax cast:
                    expression = cast.Expression;
                    continue;
                case AwaitExpressionSyntax awaitExpression:
                    awaited = true;
                    expression = awaitExpression.Expression;
                    continue;
                case AssignmentExpressionSyntax assignment when isAsync:
                    expression = assignment.Right;
                    continue;
            }

            break;
        }

        if (expression is AnonymousFunctionExpressionSyntax)
        {
            return true;
        }

        if (isAsync)
        {
            return awaited;
        }

        return expression is InvocationExpressionSyntax invocation
            && semanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol is IMethodSymbol target
            && !IsFramework(target.ContainingAssembly);
    }

    private static bool IsFramework(IAssemblySymbol? assembly) =>
        assembly is null
        || FrameworkAssemblyPrefixes.Any(prefix => assembly.Name.StartsWith(prefix, StringComparison.Ordinal));

    private static void Report(SyntaxNodeAnalysisContext context, Location location, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, location, message));
}
