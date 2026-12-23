using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BareBadRequestAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0012";

    private const int BadRequest = 400;
    private const string StatusCodeMethodName = "StatusCode";
    private const string ProblemMethodName = "Problem";
    private const string StatusCodeParameterName = "statusCode";

    private static readonly string[] ResultTypeNames =
    [
        "Microsoft.AspNetCore.Http.TypedResults",
        "Microsoft.AspNetCore.Http.Results",
        "Microsoft.AspNetCore.Mvc.ControllerBase",
    ];

    private static readonly string[] RefusalMethodNames = ["BadRequest", "ValidationProblem"];

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Refuse a request with a GameException, not a bare 400",
        messageFormat: "Don't refuse a request with '{0}'. Throw a GameException with a GameErrorType, so the game gets an error code it knows.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Endpoints refuse a request by throwing a GameException. Its handler answers with the error code the " +
            "game expects, and tests can check which error it was. A bare 400, from BadRequest, ValidationProblem, " +
            "StatusCode(400) or Problem(statusCode: 400), has neither. Test projects are exempt.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (TestMethods.IsTestFrameworkReferencedBy(startContext.Compilation))
            {
                return;
            }

            var resultTypes = new HashSet<INamedTypeSymbol>(
                ResultTypeNames.Select(startContext.Compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>(),
                SymbolEqualityComparer.Default);
            if (resultTypes.Count == 0)
            {
                return;
            }

            startContext.RegisterOperationAction(
                operationContext => AnalyzeCall(operationContext, resultTypes),
                OperationKind.Invocation,
                OperationKind.MethodReference);
        });
    }

    private static void AnalyzeCall(OperationAnalysisContext context, HashSet<INamedTypeSymbol> resultTypes)
    {
        var (method, arguments) = context.Operation switch
        {
            IInvocationOperation invocation => (invocation.TargetMethod, invocation.Arguments),
            IMethodReferenceOperation reference => (reference.Method, ImmutableArray<IArgumentOperation>.Empty),
            _ => (null, ImmutableArray<IArgumentOperation>.Empty),
        };

        if (method?.ContainingType is not { } type
            || !resultTypes.Contains(type.OriginalDefinition)
            || !IsRefusal(method, arguments, context.Operation is IMethodReferenceOperation)
            || !GeneratedCode.IsWrittenByPeople(context.Operation.Syntax.GetLocation()))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rule, context.Operation.Syntax.GetLocation(), $"{type.Name}.{method.Name}"));
    }

    private static bool IsRefusal(IMethodSymbol method, ImmutableArray<IArgumentOperation> arguments, bool isReference)
    {
        if (RefusalMethodNames.Contains(method.Name))
        {
            return true;
        }

        if (isReference)
        {
            return false;
        }

        return method.Name switch
        {
            StatusCodeMethodName => arguments.Any(argument => IsBadRequestValue(argument.Value)),
            ProblemMethodName => arguments.Any(argument => argument.Parameter?.Name == StatusCodeParameterName && IsBadRequestValue(argument.Value)),
            _ => false,
        };
    }

    private static bool IsBadRequestValue(IOperation value)
    {
        while (value is IConversionOperation conversion)
        {
            value = conversion.Operand;
        }

        return value.ConstantValue is { HasValue: true, Value: int code } && code == BadRequest;
    }
}
