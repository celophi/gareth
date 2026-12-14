using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers;

internal sealed class ProviderOnlyMember(string typeMetadataName, string? memberName, string provider, string controlled)
{
    public string TypeMetadataName { get; } = typeMetadataName;

    public string Provider { get; } = provider;

    public string Controlled { get; } = controlled;

    public bool Matches(ISymbol member) => memberName is null || member.Name == memberName;

    public static string DisplayName(ISymbol member) =>
        member is IMethodSymbol { MethodKind: MethodKind.Constructor }
            ? $"new {member.ContainingType.Name}"
            : $"{member.ContainingType.Name}.{member.Name}";
}
