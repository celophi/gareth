using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gareth.Analyzers;

internal static class TopLevelTypes
{
    public static IReadOnlyList<MemberDeclarationSyntax> In(SyntaxNode root) =>
        root.DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .OfType<MemberDeclarationSyntax>()
            .Where(member => member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            .Where(declaration => !declaration.Modifiers.Any(SyntaxKind.FileKeyword))
            .GroupBy(TypeKey)
            .Select(group => group.First())
            .ToList();

    public static SyntaxToken Identifier(MemberDeclarationSyntax declaration) => declaration switch
    {
        BaseTypeDeclarationSyntax type => type.Identifier,
        DelegateDeclarationSyntax @delegate => @delegate.Identifier,
        _ => default,
    };

    public static IReadOnlyList<string> TypeParameterNames(MemberDeclarationSyntax declaration) =>
        TypeParameters(declaration)?.Parameters.Select(parameter => parameter.Identifier.ValueText).ToList()
        ?? [];

    public static string DisplayName(MemberDeclarationSyntax declaration)
    {
        var typeParameters = TypeParameterNames(declaration);
        return Identifier(declaration).ValueText + (typeParameters.Count == 0 ? string.Empty : $"<{string.Join(", ", typeParameters)}>");
    }

    public static bool IsPartial(MemberDeclarationSyntax declaration) => declaration.Modifiers.Any(SyntaxKind.PartialKeyword);

    private static string TypeKey(MemberDeclarationSyntax declaration)
    {
        var @namespace = string.Join(
            ".",
            declaration.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(ns => ns.Name.ToString()));

        return $"{@namespace}.{Identifier(declaration).ValueText}`{TypeParameterNames(declaration).Count}";
    }

    private static TypeParameterListSyntax? TypeParameters(MemberDeclarationSyntax declaration) => declaration switch
    {
        TypeDeclarationSyntax type => type.TypeParameterList,
        DelegateDeclarationSyntax @delegate => @delegate.TypeParameterList,
        _ => null,
    };
}
