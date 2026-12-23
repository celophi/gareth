using System;
using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DisplayNameAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0016";

    private static readonly Regex SubjectShouldBehavior = new(@"^\S.*? should \S", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static readonly Regex SubjectShould = new(@"^\S.*? should ", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A test's display name reads \"<subject> should <behavior>\"",
        messageFormat: "{0}",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Every test has a DisplayName that names what is tested, then \"should\", then what it should do, " +
            "with any criteria after \"when\": \"Get payment balance should return the player's gems\". A theory " +
            "may leave the behavior to the first argument of each row. The test output then reads as a specification " +
            "of the system.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (startContext.Compilation.GetTypeByMetadataName(XunitAttributes.FactTypeName) is { } factType)
            {
                var theoryType = startContext.Compilation.GetTypeByMetadataName(XunitAttributes.TheoryTypeName);
                startContext.RegisterSymbolAction(symbolContext => AnalyzeMethod(symbolContext, factType, theoryType), SymbolKind.Method);
            }
        });
    }

    private static void AnalyzeMethod(SymbolAnalysisContext context, INamedTypeSymbol factType, INamedTypeSymbol? theoryType)
    {
        var method = (IMethodSymbol)context.Symbol;
        if (XunitAttributes.FirstOf(method, factType) is not { } test
            || XunitAttributes.DisplayNameLocationOf(test) is not { } location
            || !GeneratedCode.IsWrittenByPeople(location))
        {
            return;
        }

        var pattern = theoryType is not null && XunitAttributes.FirstOf(method, theoryType) is not null ? SubjectShould : SubjectShouldBehavior;
        var message = XunitAttributes.DisplayNameOf(test) switch
        {
            null => $"Test '{method.Name}' must have a DisplayName that reads \"<subject> should <behavior>\".",
            var displayName when !pattern.IsMatch(displayName) =>
                $"Test '{method.Name}' has the display name \"{displayName}\", which must read \"<subject> should <behavior>\".",
            _ => null,
        };

        if (message is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, location, message));
        }
    }
}
