using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ProjectReferenceAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0025";

    private const string ProjectName = "Gareth";
    private const string Api = "Gareth.Api";
    private const string Application = "Gareth.Application";
    private const string Domain = "Gareth.Domain";
    private const string Infrastructure = "Gareth.Infrastructure";
    private const string Shared = "Gareth.Shared";
    private const string Tools = "Gareth.Tools";

    private static readonly Dictionary<string, string[]> AllowedReferences = new(StringComparer.Ordinal)
    {
        [Domain] = [],
        [Shared] = [],
        [Application] = [Domain],
        [Infrastructure] = [Domain, Shared],
        [Api] = [Application, Domain, Infrastructure, Shared],
        [ProjectName] = [Shared],
        [Tools] = [Shared],
    };

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A project references only the projects it's allowed to",
        messageFormat: "{0}",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each project knows only the projects below it. The domain knows no other project, and the " +
            "application knows only the domain, so the game's rules don't depend on the dashboard, HTTP or MongoDB.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff.Append(WellKnownDiagnosticTags.CompilationEnd).ToArray());

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(Analyze);
    }

    private static void Analyze(CompilationAnalysisContext context)
    {
        var project = context.Compilation.AssemblyName;
        if (project is null || !IsOurs(project) || TestMethods.IsTestFrameworkReferencedBy(context.Compilation))
        {
            return;
        }

        if (!AllowedReferences.TryGetValue(project, out var allowed))
        {
            Report(context, $"'{project}' isn't in the list of projects. Decide which projects it may reference, and add it to ProjectReferenceAnalyzer.");
            return;
        }

        foreach (var reference in context.Compilation.ReferencedAssemblyNames
            .Select(assembly => assembly.Name)
            .Where(name => IsOurs(name) && !allowed.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal))
        {
            var may = allowed.Length == 0 ? "no other project" : "only " + string.Join(", ", allowed);
            Report(context, $"'{project}' references '{reference}'. It may reference {may}.");
        }
    }

    private static void Report(CompilationAnalysisContext context, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, Location.None, message));

    private static bool IsOurs(string assemblyName) =>
        assemblyName.Equals(ProjectName, StringComparison.Ordinal)
        || assemblyName.StartsWith(ProjectName + ".", StringComparison.Ordinal);
}
