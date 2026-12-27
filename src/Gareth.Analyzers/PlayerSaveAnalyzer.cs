using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PlayerSaveAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0026";

    private const string PlayerTypeName = "Player";
    private const string RepositorySuffix = "Repository";
    private const string AddMethodName = "AddIfAbsentAsync";
    private const string PlayerChangesTypeName = "PlayerChanges";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A player is saved only by PlayerChanges",
        messageFormat: "'{0}' saves a player itself with '{1}'. Make the change through IPlayerChanges, which saves it with the version check.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "PlayerChanges loads a player, makes the change, settles the missions and saves. When another request " +
            "saved the player first, it starts again. A class that saves a player itself can lose a change without anyone noticing.",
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
                startContext.RegisterOperationAction(Analyze, OperationKind.Invocation, OperationKind.MethodReference);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context)
    {
        var method = context.Operation is IInvocationOperation invocation
            ? invocation.TargetMethod
            : ((IMethodReferenceOperation)context.Operation).Method;
        var user = context.ContainingSymbol.ContainingType;

        if (SavesAPlayer(method) && user?.Name != PlayerChangesTypeName)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule, context.Operation.Syntax.GetLocation(), (user ?? context.ContainingSymbol).Name, $"{method.ContainingType.Name}.{method.Name}"));
        }
    }

    private static bool SavesAPlayer(IMethodSymbol method) =>
        method.Name != AddMethodName
        && method.ContainingType.Name.EndsWith(RepositorySuffix, StringComparison.Ordinal)
        && method.DeclaredAccessibility == Accessibility.Public
        && method.Parameters.Any(parameter => IsPlayer(parameter.Type));

    private static bool IsPlayer(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => IsPlayer(array.ElementType),
            INamedTypeSymbol named => named.Name == PlayerTypeName || named.TypeArguments.Any(IsPlayer),
            _ => false,
        };
}
