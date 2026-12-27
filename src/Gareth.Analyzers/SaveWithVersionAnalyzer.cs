using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SaveWithVersionAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0030";

    private const string MongoNamespace = "MongoDB";
    private const string SavesTypeName = "VersionedSaves";
    private const string VersionedTypeName = "IVersionedDataModel";
    private const string UpdateTypeName = "UpdateDefinition";
    private const string SaveAnswerTypeName = "DocumentSave";
    private const string TryPrefix = "Try";

    private static readonly ImmutableHashSet<string> WholeDocumentWrites = ImmutableHashSet.Create(
        "ReplaceOne", "ReplaceOneAsync", "FindOneAndReplace", "FindOneAndReplaceAsync", "BulkWrite", "BulkWriteAsync");

    private static readonly ImmutableHashSet<string> Updates = ImmutableHashSet.Create(
        "UpdateOne", "UpdateOneAsync", "UpdateMany", "UpdateManyAsync", "FindOneAndUpdate", "FindOneAndUpdateAsync");

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A save never overwrites someone else's",
        messageFormat: "{0}",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Two requests can load the same document, change it and save it. Without a version check the last save " +
            "wipes out the first one. VersionedSaves saves a document only when nobody saved it since it was loaded, and the " +
            "caller has to look at the answer, to load it again and make the change again.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (!TestMethods.IsTestFrameworkReferencedBy(startContext.Compilation))
            {
                startContext.RegisterOperationAction(AnalyzeWrite, OperationKind.Invocation, OperationKind.MethodReference);
                startContext.RegisterOperationAction(AnalyzeRawUpdate, OperationKind.Conversion);
                startContext.RegisterOperationAction(AnalyzeAnswer, OperationKind.Invocation);
            }
        });
    }

    private static void AnalyzeWrite(OperationAnalysisContext context)
    {
        var (method, receiver) = context.Operation is IInvocationOperation invocation
            ? (invocation.TargetMethod, invocation.Instance ?? invocation.Arguments.FirstOrDefault()?.Value)
            : (((IMethodReferenceOperation)context.Operation).Method, ((IMethodReferenceOperation)context.Operation).Instance);

        if (Namespaces.RootOf(method.ContainingType) != MongoNamespace || IsInVersionedSaves(context.ContainingSymbol))
        {
            return;
        }

        if (WholeDocumentWrites.Contains(method.Name))
        {
            Report(context, $"'{method.Name}' overwrites a whole document, even when someone saved it a moment ago. " +
                "Save it through VersionedSaves, or update only the fields that change.");
        }
        else if (Updates.Contains(method.Name) && StoredTypeOf(receiver) is { } stored && IsVersioned(stored))
        {
            Report(context, $"'{method.Name}' changes a '{stored.Name}' without raising its version, so another request can undo it. " +
                "Go through VersionedSaves.");
        }
    }

    private static void AnalyzeRawUpdate(OperationAnalysisContext context)
    {
        var conversion = (IConversionOperation)context.Operation;
        if (conversion.OperatorMethod is not null
            && conversion.Type?.Name == UpdateTypeName
            && Namespaces.RootOf(conversion.Type) == MongoNamespace
            && !IsInVersionedSaves(context.ContainingSymbol))
        {
            Report(context, "This update is written by hand, so nothing shows whether it overwrites a whole document. " +
                "Save it through VersionedSaves, or name the fields that change with Builders.");
        }
    }

    private static void AnalyzeAnswer(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (AnswersWhetherItSaved(invocation.TargetMethod) && IsDropped(invocation))
        {
            Report(context, $"Nobody looks at the answer of '{invocation.TargetMethod.Name}', so a save that lost to another one goes " +
                "unnoticed. When it wasn't saved, load again and make the change again, as SaveTries does.");
        }
    }

    private static bool AnswersWhetherItSaved(IMethodSymbol method) =>
        method.ReturnType is INamedTypeSymbol { TypeArguments.Length: 1 } task
        && (task.TypeArguments[0].Name == SaveAnswerTypeName
            || (method.Name.StartsWith(TryPrefix, StringComparison.Ordinal) && task.TypeArguments[0].SpecialType == SpecialType.System_Boolean));

    private static bool IsDropped(IOperation answer) =>
        answer.Parent switch
        {
            IExpressionStatementOperation => true,
            ISimpleAssignmentOperation { Target: IDiscardOperation } => true,
            IConversionOperation { Type: not INamedTypeSymbol { IsGenericType: true } } => answer is IInvocationOperation,
            IAwaitOperation awaited => IsDropped(awaited),
            _ => false,
        };

    private static ITypeSymbol? StoredTypeOf(IOperation? receiver)
    {
        while (receiver is IConversionOperation { IsImplicit: true } conversion)
        {
            receiver = conversion.Operand;
        }

        return receiver?.Type is INamedTypeSymbol { TypeArguments.Length: 1 } collection ? collection.TypeArguments[0] : null;
    }

    private static bool IsVersioned(ITypeSymbol type) =>
        type.AllInterfaces.Any(implemented => implemented.Name == VersionedTypeName)
        || (type is ITypeParameterSymbol parameter && parameter.ConstraintTypes.Any(constraint => constraint.Name == VersionedTypeName));

    private static bool IsInVersionedSaves(ISymbol user) => user.ContainingType?.Name == SavesTypeName;

    private static void Report(OperationAnalysisContext context, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, context.Operation.Syntax.GetLocation(), message));
}
