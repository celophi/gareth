using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TestNumberAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0010";

    private const string Prefix = "Test";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Tests must be numbered from Test1, with no gaps",
        messageFormat: "{0}",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each test method is named Test followed by a number, and a class's tests, in all its parts, " +
            "are numbered 1 to the number of tests, with no gaps. The display name says what the test checks.",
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
                startContext.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
            }
        });
    }

    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        var tests = type.GetMembers().OfType<IMethodSymbol>().Where(TestMethods.IsTestMethod).ToList();
        if (tests.Count == 0)
        {
            return;
        }

        var numbered = new List<(IMethodSymbol Method, int Number)>();
        foreach (var test in tests)
        {
            if (NumberOf(test.Name) is { } number)
            {
                numbered.Add((test, number));
            }
            else
            {
                Report(context, test, $"Test '{test.Name}' must be named {Prefix} followed by its number, such as {Prefix}1.");
            }
        }

        var taken = new HashSet<int>(numbered.Select(test => test.Number));
        var missing = new Queue<int>(Enumerable.Range(1, tests.Count).Where(number => !taken.Contains(number)));
        foreach (var (method, number) in numbered.Where(test => test.Number > tests.Count).OrderBy(test => test.Number))
        {
            var suggestion = missing.Count > 0 ? $" Rename it {Prefix}{missing.Dequeue().ToString(CultureInfo.InvariantCulture)}." : string.Empty;
            Report(
                context,
                method,
                $"Test '{method.Name}' is out of order: the {tests.Count.ToString(CultureInfo.InvariantCulture)} tests of '{type.Name}' " +
                $"must be numbered 1 to {tests.Count.ToString(CultureInfo.InvariantCulture)}, with no gaps.{suggestion}");
        }
    }

    private static int? NumberOf(string name) =>
        name.Length > Prefix.Length
            && name.StartsWith(Prefix, System.StringComparison.Ordinal)
            && name[Prefix.Length] != '0'
            && name.Skip(Prefix.Length).All(character => character is >= '0' and <= '9')
            && int.TryParse(name.Substring(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    private static void Report(SymbolAnalysisContext context, IMethodSymbol method, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, method.Locations[0], message));
}
