using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gareth.Analyzers;

internal static class TestSteps
{
    public const string StepsTypeName = "Gareth.Testing.Steps";

    public static TestStep? AsStep(StatementSyntax statement, SemanticModel semanticModel, INamedTypeSymbol stepsType, CancellationToken cancellationToken) =>
        statement is ExpressionStatementSyntax { Expression: InvocationExpressionSyntax invocation }
            ? StepOf(invocation, semanticModel, stepsType, cancellationToken)
            : null;

    public static TestStep? StepOf(InvocationExpressionSyntax invocation, SemanticModel semanticModel, INamedTypeSymbol stepsType, CancellationToken cancellationToken)
    {
        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
            || !SymbolEqualityComparer.Default.Equals(method.ContainingType, stepsType))
        {
            return null;
        }

        return method.Name switch
        {
            nameof(TestStep.Given) => TestStep.Given,
            nameof(TestStep.When) => TestStep.When,
            nameof(TestStep.Then) => TestStep.Then,
            _ => null,
        };
    }

    public static IReadOnlyList<StatementSyntax> CodeOfWhen(BlockSyntax body, SemanticModel semanticModel, INamedTypeSymbol stepsType, CancellationToken cancellationToken)
    {
        var code = new List<StatementSyntax>();
        var inWhen = false;
        foreach (var statement in body.Statements)
        {
            if (AsStep(statement, semanticModel, stepsType, cancellationToken) is { } step)
            {
                if (inWhen)
                {
                    break;
                }

                inWhen = step == TestStep.When;
                continue;
            }

            if (inWhen)
            {
                code.Add(statement);
            }
        }

        return code;
    }

    public static IReadOnlyList<StatementSyntax> CodeAfterFirstThen(BlockSyntax body, SemanticModel semanticModel, INamedTypeSymbol stepsType, CancellationToken cancellationToken)
    {
        var code = new List<StatementSyntax>();
        var afterThen = false;
        foreach (var statement in body.Statements)
        {
            if (AsStep(statement, semanticModel, stepsType, cancellationToken) is { } step)
            {
                afterThen |= step == TestStep.Then;
                continue;
            }

            if (afterThen)
            {
                code.Add(statement);
            }
        }

        return code;
    }
}
