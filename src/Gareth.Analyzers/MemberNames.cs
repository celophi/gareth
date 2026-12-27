using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Gareth.Analyzers;

internal static class MemberNames
{
    private const string TopLevelStatementsName = "Program";

    public static SyntaxNode MemberAround(SyntaxNode node) =>
        node.FirstAncestorOrSelf<MemberDeclarationSyntax>(member => member is not BaseTypeDeclarationSyntax and not BaseNamespaceDeclarationSyntax)
            ?? node;

    public static string NameOf(SyntaxNode member, ISymbol user) =>
        member switch
        {
            MethodDeclarationSyntax method => method.Identifier.Text,
            ConstructorDeclarationSyntax constructor => constructor.Identifier.Text,
            PropertyDeclarationSyntax property => property.Identifier.Text,
            BaseFieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.Text,
            GlobalStatementSyntax => TopLevelStatementsName,
            _ => user.Name,
        };
}
