namespace Gareth.Analyzers;

internal static class RuleHelp
{
    public static string LinkFor(string ruleId) =>
        $"https://github.com/celophi/gareth/blob/master/docs/coding-rules.md#{ruleId.ToLowerInvariant()}";
}
