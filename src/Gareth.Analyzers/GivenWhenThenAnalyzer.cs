using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GivenWhenThenAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0004";

    private const string StepsTypeName = "Gareth.Testing.Steps";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Tests must be written as Given, When and Then steps",
        messageFormat: "{0}",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A test method's body is a series of steps from Gareth.Testing.Steps: zero or more " +
            "Given steps, then exactly one When step, then one or more Then steps. Each step is a statement directly in " +
            "the test method's body, has a description, and is followed by the code that carries it out.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId));

    private enum Step
    {
        Given,
        When,
        Then,
    }

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.GetTypeByMetadataName(StepsTypeName) is not { } stepsType)
            {
                return;
            }

            startContext.RegisterSyntaxNodeAction(
                nodeContext => AnalyzeTestMethod(nodeContext, stepsType),
                SyntaxKind.MethodDeclaration);

            startContext.RegisterSyntaxNodeAction(
                nodeContext => AnalyzeStepPlacement(nodeContext, stepsType),
                SyntaxKind.InvocationExpression);
        });
    }

    private static void AnalyzeTestMethod(SyntaxNodeAnalysisContext context, INamedTypeSymbol stepsType)
    {
        var methodSyntax = (MethodDeclarationSyntax)context.Node;
        if (context.SemanticModel.GetDeclaredSymbol(methodSyntax, context.CancellationToken) is not { } method
            || !TestMethods.IsTestMethod(method))
        {
            return;
        }

        if (methodSyntax.Body is not { } body)
        {
            Report(context, methodSyntax.Identifier, $"Test '{method.Name}' must have a block body made of Given, When and Then steps.");
            return;
        }

        Step? currentStep = null;
        StatementSyntax? currentStepStatement = null;
        var currentStepHasCode = false;
        var hasWhen = false;
        var hasThen = false;

        foreach (var statement in body.Statements)
        {
            var step = AsStep(statement, context.SemanticModel, stepsType, context.CancellationToken);

            if (step is null)
            {
                if (currentStep is null)
                {
                    Report(context, statement, $"Test '{method.Name}' must start with a Given or When step.");
                    return;
                }

                currentStepHasCode = true;
                continue;
            }

            if (currentStep is { } previousStep && !currentStepHasCode)
            {
                Report(context, currentStepStatement!, $"The {previousStep} step must be followed by the code that carries it out.");
            }

            var stepOutOfOrder = step.Value switch
            {
                Step.Given when hasWhen => "Given steps must come before the When step.",
                Step.When when hasWhen => "A test can have only one When step. Split the test, or make the earlier steps Given steps.",
                Step.Then when !hasWhen => "Then steps must come after the When step.",
                _ => null,
            };

            if (stepOutOfOrder is not null)
            {
                Report(context, statement, stepOutOfOrder);
            }

            hasWhen |= step == Step.When;
            hasThen |= step == Step.Then && hasWhen;
            currentStep = step;
            currentStepStatement = statement;
            currentStepHasCode = false;
        }

        if (currentStep is { } lastStep && !currentStepHasCode)
        {
            Report(context, currentStepStatement!, $"The {lastStep} step must be followed by the code that carries it out.");
        }

        if (!hasWhen)
        {
            Report(context, methodSyntax.Identifier, $"Test '{method.Name}' must have a When step.");
        }
        else if (!hasThen)
        {
            Report(context, methodSyntax.Identifier, $"Test '{method.Name}' must have at least one Then step after its When step.");
        }
    }

    private static void AnalyzeStepPlacement(SyntaxNodeAnalysisContext context, INamedTypeSymbol stepsType)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;
        if (StepOf(invocation, context.SemanticModel, stepsType, context.CancellationToken) is not { } step)
        {
            return;
        }

        var isDirectlyInTestMethodBody =
            invocation.Parent is ExpressionStatementSyntax { Parent: BlockSyntax { Parent: MethodDeclarationSyntax method } }
            && context.SemanticModel.GetDeclaredSymbol(method, context.CancellationToken) is { } methodSymbol
            && TestMethods.IsTestMethod(methodSymbol);

        if (!isDirectlyInTestMethodBody)
        {
            Report(context, invocation, $"The {step} step must be a statement directly in a test method's body, not in a helper, block, lambda or local function.");
            return;
        }

        var description = invocation.ArgumentList.Arguments.FirstOrDefault() is { } argument
            ? context.SemanticModel.GetConstantValue(argument.Expression, context.CancellationToken)
            : default;

        if (!description.HasValue || description.Value is not string text || string.IsNullOrWhiteSpace(text))
        {
            Report(context, invocation, $"The {step} step must have a description that is a constant, non-empty string.");
        }
    }

    private static Step? AsStep(StatementSyntax statement, SemanticModel semanticModel, INamedTypeSymbol stepsType, System.Threading.CancellationToken cancellationToken) =>
        statement is ExpressionStatementSyntax { Expression: InvocationExpressionSyntax invocation }
            ? StepOf(invocation, semanticModel, stepsType, cancellationToken)
            : null;

    private static Step? StepOf(InvocationExpressionSyntax invocation, SemanticModel semanticModel, INamedTypeSymbol stepsType, System.Threading.CancellationToken cancellationToken)
    {
        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
            || !SymbolEqualityComparer.Default.Equals(method.ContainingType, stepsType))
        {
            return null;
        }

        return method.Name switch
        {
            nameof(Step.Given) => Step.Given,
            nameof(Step.When) => Step.When,
            nameof(Step.Then) => Step.Then,
            _ => null,
        };
    }

    private static void Report(SyntaxNodeAnalysisContext context, SyntaxNode node, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, node.GetLocation(), message));

    private static void Report(SyntaxNodeAnalysisContext context, SyntaxToken token, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, token.GetLocation(), message));
}
