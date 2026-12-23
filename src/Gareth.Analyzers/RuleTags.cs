using Microsoft.CodeAnalysis;

namespace Gareth.Analyzers;

internal static class RuleTags
{
    public static readonly string[] CannotBeSwitchedOff = [WellKnownDiagnosticTags.NotConfigurable];
}
