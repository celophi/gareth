using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StoredTypeOwnerAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0024";

    private const string IdAttributeName = "BsonIdAttribute";
    private const string ProvidersNamespaceName = "Providers";
    private const string StoredTypeSuffix = "DataModel";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A stored type is loaded and saved by one class",
        messageFormat: "'{0}' {1}",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each document in the database has one class that loads and saves it, usually its repository. Anything " +
            "else that reads or writes the document skips the rules and the version check that come with the repository. That " +
            "class only writes what it's given as a domain object, so nothing is saved that the domain never saw.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff.Append(WellKnownDiagnosticTags.CompilationEnd).ToArray());

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(startContext =>
        {
            if (TestMethods.IsTestFrameworkReferencedBy(startContext.Compilation))
            {
                return;
            }

            var uses = new ConcurrentBag<Use>();
            startContext.RegisterSemanticModelAction(modelContext => Collect(modelContext, uses));
            startContext.RegisterCompilationEndAction(endContext => Report(endContext, uses));
        });
    }

    private static void Collect(SemanticModelAnalysisContext context, ConcurrentBag<Use> uses)
    {
        var root = context.SemanticModel.SyntaxTree.GetRoot(context.CancellationToken);

        foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
        {
            if (name.FirstAncestorOrSelf<UsingDirectiveSyntax>() is not null
                || context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol is not { } symbol
                || name.Ancestors().OfType<BaseTypeDeclarationSyntax>().LastOrDefault() is not { } declaration
                || context.SemanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not { } user
                || IsInProviders(user))
            {
                continue;
            }

            var callsProvider = symbol is IMethodSymbol && IsInProviders(symbol);
            if (callsProvider)
            {
                ReportWriteWithoutDomainObject(context, name, (IMethodSymbol)symbol);
            }

            foreach (var stored in TypesIn(symbol).Where(IsStoredDocument))
            {
                uses.Add(new Use(stored, user, name.GetLocation(), callsProvider));
            }
        }
    }

    private static void ReportWriteWithoutDomainObject(SemanticModelAnalysisContext context, SimpleNameSyntax name, IMethodSymbol write)
    {
        if (write.Parameters.SelectMany(parameter => NamedTypesIn(parameter.Type)).FirstOrDefault(IsStoredDocument) is not { } stored)
        {
            return;
        }

        var method = MethodAround(name, context.SemanticModel, context.CancellationToken);
        var domainName = DomainNameOf(stored);
        var isGivenDomainObject = method is not null && method.Parameters
            .SelectMany(parameter => NamedTypesIn(parameter.Type))
            .Any(type => type.Name.EndsWith(domainName, StringComparison.Ordinal) && !IsInProviders(type));

        if (!isGivenDomainObject)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                name.GetLocation(),
                method?.Name ?? write.Name,
                $"writes the stored type '{stored.Name}' without being given a '{domainName}'. Turn what you have into a '{domainName}' " +
                "first, so its rules apply, and save that."));
        }
    }

    private static IMethodSymbol? MethodAround(SyntaxNode node, SemanticModel model, CancellationToken cancellationToken) =>
        node.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault() is { } declaration
            ? model.GetDeclaredSymbol(declaration, cancellationToken) as IMethodSymbol
            : null;

    private static string DomainNameOf(INamedTypeSymbol stored) =>
        stored.Name.EndsWith(StoredTypeSuffix, StringComparison.Ordinal)
            ? stored.Name.Substring(0, stored.Name.Length - StoredTypeSuffix.Length)
            : stored.Name;

    private static void Report(CompilationAnalysisContext context, ConcurrentBag<Use> uses)
    {
        foreach (var usesOfType in uses.GroupBy(use => use.Stored, SymbolEqualityComparer.Default))
        {
            var stored = (INamedTypeSymbol)usesOfType.Key!;
            var users = usesOfType
                .GroupBy(use => use.User, SymbolEqualityComparer.Default)
                .Where(group => !IsConverter((INamedTypeSymbol)group.Key!, group))
                .OrderBy(group => group.Key!.ToDisplayString(), StringComparer.Ordinal)
                .ToList();

            var isDeclaredHere = SymbolEqualityComparer.Default.Equals(stored.ContainingAssembly, context.Compilation.Assembly);
            if (isDeclaredHere && users.Count < 2)
            {
                continue;
            }

            foreach (var user in users)
            {
                var owners = users.Where(other => other != user).Select(other => $"'{other.Key!.Name}'").ToList();
                var owner = isDeclaredHere ? string.Join(" and ", owners) + " too" : $"'{stored.ContainingAssembly.Name}'";
                var first = user
                    .OrderBy(use => use.Location.SourceTree!.FilePath, StringComparer.Ordinal)
                    .ThenBy(use => use.Location.SourceSpan.Start)
                    .First();

                context.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    first.Location,
                    user.Key!.Name,
                    $"uses the stored type '{stored.Name}', which belongs to {owner}. One class loads and saves it: go through that class instead."));
            }
        }
    }

    private static bool IsConverter(INamedTypeSymbol user, IEnumerable<Use> uses) =>
        user.IsStatic && !uses.Any(use => use.CallsProvider);

    private static bool IsStoredDocument(INamedTypeSymbol type) =>
        type.GetMembers().OfType<IPropertySymbol>().Any(property =>
            property.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == IdAttributeName));

    private static IEnumerable<INamedTypeSymbol> TypesIn(ISymbol symbol) =>
        symbol switch
        {
            ITypeSymbol type => NamedTypesIn(type),
            IMethodSymbol method => NamedTypesIn(method.ReturnType)
                .Concat(method.Parameters.SelectMany(parameter => NamedTypesIn(parameter.Type))),
            _ => [],
        };

    private static IEnumerable<INamedTypeSymbol> NamedTypesIn(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => NamedTypesIn(array.ElementType),
            INamedTypeSymbol named => named.TypeArguments.SelectMany(NamedTypesIn).Prepend(named.OriginalDefinition),
            _ => [],
        };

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

    private sealed class Use(INamedTypeSymbol stored, INamedTypeSymbol user, Location location, bool callsProvider)
    {
        public INamedTypeSymbol Stored { get; } = stored;

        public INamedTypeSymbol User { get; } = user;

        public Location Location { get; } = location;

        public bool CallsProvider { get; } = callsProvider;
    }
}
