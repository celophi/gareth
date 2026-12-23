using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MongoInProviderTestsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0017";

    private const string MongoNamespace = "MongoDB";
    private const string ProvidersNamespaceName = "Providers";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Only provider tests use MongoDB directly",
        messageFormat: "'{0}' uses MongoDB directly. Only provider tests, in a Providers namespace, may: test through the provider or the repository instead.",
        category: "Testing",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "MongoDB is reached only through the database provider, so only the provider's own tests, in a " +
            "Providers namespace, use its types: the driver, BSON documents and the serializer. Other tests go " +
            "through the provider or the repository, and the provider tests cover how data is stored.",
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
            if (TestMethods.IsTestFrameworkReferencedBy(compilation)
                && compilation.ReferencedAssemblyNames.Any(assembly => IsMongoName(assembly.Name)))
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
                || !IsMongo(symbol)
                || context.SemanticModel.GetEnclosingSymbol(name.SpanStart, context.CancellationToken) is not { } user
                || IsInProviders(user))
            {
                continue;
            }

            var member = name.FirstAncestorOrSelf<MemberDeclarationSyntax>(node => node is not BaseTypeDeclarationSyntax and not BaseNamespaceDeclarationSyntax)
                ?? (SyntaxNode)name;
            if (reportedMembers.Add(member))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, name.GetLocation(), MemberNameOf(member, user)));
            }
        }
    }

    private static bool IsMongo(ISymbol symbol)
    {
        var type = symbol as ITypeSymbol ?? symbol.ContainingType;
        if (type is IArrayTypeSymbol array)
        {
            type = array.ElementType;
        }

        var ns = type?.ContainingNamespace;
        while (ns is { ContainingNamespace.IsGlobalNamespace: false })
        {
            ns = ns.ContainingNamespace;
        }

        return ns is { IsGlobalNamespace: false } && ns.Name == MongoNamespace;
    }

    private static bool IsMongoName(string assemblyName) =>
        assemblyName.Equals(MongoNamespace, StringComparison.Ordinal)
        || assemblyName.StartsWith(MongoNamespace + ".", StringComparison.Ordinal);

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

    private static string MemberNameOf(SyntaxNode member, ISymbol user) =>
        member switch
        {
            MethodDeclarationSyntax method => method.Identifier.Text,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.Text,
            PropertyDeclarationSyntax property => property.Identifier.Text,
            BaseFieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.Text,
            _ => user.Name,
        };
}
