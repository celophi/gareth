using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Gareth.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NoInheritanceAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "BSP0008";

    internal static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Types must not inherit from our own types",
        messageFormat: "'{0}' must not inherit from '{1}'. Share code by composition instead: give '{0}' a '{1}', or move the shared part to a type of its own.",
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A class or record must not inherit from a class or record of our own, declared in the same " +
            "project or in another project whose assembly name starts the same way, such as 'Gareth.'. Inheriting " +
            "from a framework or library type, such as Exception, Attribute or DiagnosticAnalyzer, is allowed, " +
            "because those types can only be used that way. Implementing interfaces is allowed.",
        helpLinkUri: RuleHelp.LinkFor(DiagnosticId),
        customTags: RuleTags.CannotBeSwitchedOff);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeDeclaration, SyntaxKind.ClassDeclaration, SyntaxKind.RecordDeclaration);
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;

        if (declaration.BaseList?.Types.FirstOrDefault() is not { } baseTypeSyntax
            || context.SemanticModel.GetTypeInfo(baseTypeSyntax.Type, context.CancellationToken).Type is not INamedTypeSymbol baseType
            || baseType.TypeKind != TypeKind.Class
            || !IsOurOwn(baseType, context.Compilation)
            || !GeneratedCode.IsWrittenByPeople(baseTypeSyntax.GetLocation()))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            baseTypeSyntax.Type.GetLocation(),
            declaration.Identifier.ValueText,
            baseType.Name));
    }

    private static bool IsOurOwn(INamedTypeSymbol type, Compilation compilation) =>
        string.Equals(RootName(type.ContainingAssembly?.Name), RootName(compilation.AssemblyName), StringComparison.Ordinal);

    private static string RootName(string? assemblyName)
    {
        var name = assemblyName ?? string.Empty;
        var dot = name.IndexOf('.');
        return dot < 0 ? name : name.Substring(0, dot);
    }
}
