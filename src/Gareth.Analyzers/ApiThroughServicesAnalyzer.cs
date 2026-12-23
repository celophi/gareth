using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ApiThroughServicesAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0019";

    private const string ApplicationAssemblyName = "Gareth.Application";
    private const string DomainAssemblyName = "Gareth.Domain";
    private const string InfrastructureAssemblyName = "Gareth.Infrastructure";
    private const string ProvidersNamespaceName = "Providers";
    private const string RepositorySuffix = "Repository";
    private const string ServiceSuffix = "Service";

    private const string DomainProvider = "from the domain's providers (game data, calendar, randomness, ids)";
    private const string Repository = "a repository";
    private const string DomainService = "a domain service";
    private const string ServicesOnlyInfrastructure = "infrastructure that only services use";

    private static readonly string[] EdgeInfrastructureNamespaces =
    [
        InfrastructureAssemblyName,
        InfrastructureAssemblyName + ".Settings",
        InfrastructureAssemblyName + ".Providers.Cdn",
        InfrastructureAssemblyName + ".Providers.Signing",
    ];

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "The Api reaches the game through application services",
        messageFormat: "'{0}' uses '{1}', {2}. The Api goes through application services: call one, and let it gather what the domain needs.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Endpoints turn a request into a call to an application service and its result into a response. The " +
            "service loads the player, gathers the game data, the time and any domain service, and the domain decides. " +
            "So a project built on Gareth.Application doesn't use the domain's providers, repositories or services, nor " +
            "Gareth.Infrastructure beyond its set-up, its settings and the providers only the edge needs (CDN files " +
            "and response signing). Records of game data that a service returns may be read. Test projects are exempt.",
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
                && compilation.ReferencedAssemblyNames.Any(assembly => assembly.Name == ApplicationAssemblyName))
            {
                startContext.RegisterSemanticModelAction(AnalyzeFile);
            }
        });
    }

    private static void AnalyzeFile(SemanticModelAnalysisContext context)
    {
        var reportedMembers = new HashSet<SyntaxNode>();
        var root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            if (name is IdentifierNameSyntax { IsVar: true }
                || name.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null
                || context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol is not { } symbol
                || symbol is INamespaceSymbol
                || TypeOf(symbol) is not { } type
                || KindOf(type) is not { } kind
                || context.SemanticModel.GetEnclosingSymbol(name.SpanStart, context.CancellationToken) is not { } user)
            {
                continue;
            }

            var member = MemberNames.MemberAround(name);
            if (reportedMembers.Add(member))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, name.GetLocation(), MemberNames.NameOf(member, user), type.Name, kind));
            }
        }
    }

    private static ITypeSymbol? TypeOf(ISymbol symbol)
    {
        var type = symbol as ITypeSymbol ?? symbol.ContainingType;
        while (type is IArrayTypeSymbol array)
        {
            type = array.ElementType;
        }

        return type;
    }

    private static string? KindOf(ITypeSymbol type) =>
        type.ContainingAssembly?.Name switch
        {
            DomainAssemblyName => DomainKindOf(type),
            InfrastructureAssemblyName when !IsEdgeInfrastructure(type) => ServicesOnlyInfrastructure,
            _ => null,
        };

    private static string? DomainKindOf(ITypeSymbol type)
    {
        if (IsInProviders(type))
        {
            return type.IsRecord ? null : DomainProvider;
        }

        var names = new[] { type }.Concat(type.AllInterfaces).Select(candidate => candidate.Name).ToArray();
        if (names.Any(name => name.EndsWith(RepositorySuffix, StringComparison.Ordinal)))
        {
            return Repository;
        }

        return names.Any(name => name.EndsWith(ServiceSuffix, StringComparison.Ordinal)) ? DomainService : null;
    }

    private static bool IsInProviders(ISymbol symbol)
    {
        for (var ns = symbol.ContainingNamespace; ns is { IsGlobalNamespace: false }; ns = ns.ContainingNamespace)
        {
            if (ns.Name == ProvidersNamespaceName)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsEdgeInfrastructure(ITypeSymbol type) =>
        EdgeInfrastructureNamespaces.Contains(type.ContainingNamespace?.ToDisplayString());
}
