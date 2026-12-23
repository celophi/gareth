using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoSleepInTestsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0020";

    private static readonly ImmutableArray<(string TypeName, string MethodName)> Sleeps =
    [
        ("System.Threading.Tasks.Task", "Delay"),
        ("System.Threading.Thread", "Sleep"),
    ];

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Tests don't sleep",
        messageFormat: "'{0}' waits a set time with '{1}'. Wait for a signal instead, such as a TaskCompletionSource " +
            "the code completes, with a long deadline only so a bug fails the test instead of hanging it.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A test that sleeps guesses how long something takes. On a slow machine the guess is wrong and the " +
            "test fails for no reason, or passes without checking what it meant to. A test waits for something that " +
            "says the work is done: a task, a TaskCompletionSource completed by a mock, or a process's exit.",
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
                startContext.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
            }
        });
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;
        var location = invocation.Syntax.GetLocation();
        if (!IsSleep(method) || !GeneratedCode.IsWrittenByPeople(location))
        {
            return;
        }

        var member = MemberNames.MemberAround(invocation.Syntax);
        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            location,
            MemberNames.NameOf(member, context.ContainingSymbol),
            $"{method.ContainingType.Name}.{method.Name}"));
    }

    private static bool IsSleep(IMethodSymbol method)
    {
        var typeName = method.ContainingType.ToDisplayString();
        foreach (var (sleepType, sleepMethod) in Sleeps)
        {
            if (method.Name == sleepMethod && typeName == sleepType)
            {
                return true;
            }
        }

        return false;
    }
}
