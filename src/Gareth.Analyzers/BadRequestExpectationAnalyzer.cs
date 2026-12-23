using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BadRequestExpectationAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0011";

    private const int BadRequest = 400;
    private const string HttpStatusCodeTypeName = "System.Net.HttpStatusCode";
    private const string StatusCodesTypeName = "Microsoft.AspNetCore.Http.StatusCodes";
    private const string Status400FieldName = "Status400BadRequest";
    private const string ResponseTypeName = "System.Net.Http.HttpResponseMessage";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A test that expects a 400 must check which error it names",
        messageFormat: "Don't expect a 400 by its status code alone. Check the error the response names, such as with " +
            "ShouldBeTheFollowingServiceExceptionBadRequestAsync, so the test can't pass on a different refusal.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A test's Then steps don't check an HTTP response for a 400 by its status code. Every refusal is a " +
            "400, so a test that checks only the status passes whichever check refused the request. Check the error " +
            "code or message the response names instead.",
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
            if (!TestMethods.IsTestFrameworkReferencedBy(compilation)
                || compilation.GetTypeByMetadataName(TestSteps.StepsTypeName) is not { } stepsType)
            {
                return;
            }

            var httpStatusCode = compilation.GetTypeByMetadataName(HttpStatusCodeTypeName);
            var statusCodes = compilation.GetTypeByMetadataName(StatusCodesTypeName);
            if ((httpStatusCode is null && statusCodes is null)
                || compilation.GetTypeByMetadataName(ResponseTypeName) is not { } responseType)
            {
                return;
            }

            startContext.RegisterSyntaxNodeAction(
                nodeContext => AnalyzeTestMethod(nodeContext, stepsType, responseType, httpStatusCode, statusCodes),
                SyntaxKind.MethodDeclaration);
        });
    }

    private static void AnalyzeTestMethod(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol stepsType,
        INamedTypeSymbol responseType,
        INamedTypeSymbol? httpStatusCode,
        INamedTypeSymbol? statusCodes)
    {
        var methodSyntax = (MethodDeclarationSyntax)context.Node;
        if (methodSyntax.Body is not { } body
            || context.SemanticModel.GetDeclaredSymbol(methodSyntax, context.CancellationToken) is not { } method
            || !TestMethods.IsTestMethod(method))
        {
            return;
        }

        foreach (var statement in TestSteps.CodeAfterFirstThen(body, context.SemanticModel, stepsType, context.CancellationToken))
        {
            if (context.SemanticModel.GetOperation(statement, context.CancellationToken) is not { } operation
                || !operation.DescendantsAndSelf().Any(candidate => IsAboutAResponse(candidate, responseType)))
            {
                continue;
            }

            foreach (var expected in operation.DescendantsAndSelf().Where(candidate => IsBadRequest(candidate, httpStatusCode, statusCodes)))
            {
                if (expected.Parent is { } parent && IsBadRequest(parent, httpStatusCode, statusCodes))
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(Rule, expected.Syntax.GetLocation()));
            }
        }
    }

    private static bool IsAboutAResponse(IOperation operation, INamedTypeSymbol responseType) =>
        operation switch
        {
            IPropertyReferenceOperation reference => SymbolEqualityComparer.Default.Equals(reference.Property.ContainingType, responseType),
            IInvocationOperation invocation => IsResponse(invocation.Instance?.Type, responseType)
                || invocation.Arguments.Any(argument => IsResponse(argument.Value.Type, responseType)),
            _ => false,
        };

    private static bool IsResponse(ITypeSymbol? type, INamedTypeSymbol responseType) =>
        SymbolEqualityComparer.Default.Equals(type, responseType);

    private static bool IsBadRequest(IOperation operation, INamedTypeSymbol? httpStatusCode, INamedTypeSymbol? statusCodes) =>
        (httpStatusCode is not null
            && SymbolEqualityComparer.Default.Equals(operation.Type, httpStatusCode)
            && operation.ConstantValue is { HasValue: true, Value: int value }
            && value == BadRequest)
        || (statusCodes is not null
            && operation is IFieldReferenceOperation reference
            && SymbolEqualityComparer.Default.Equals(reference.Field.ContainingType, statusCodes)
            && reference.Field.Name == Status400FieldName);
}
