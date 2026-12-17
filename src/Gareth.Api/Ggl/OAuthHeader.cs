using System.Text.RegularExpressions;

namespace Gareth.Api.Ggl;

public static partial class OAuthHeader
{
    public const string RequestorIdParameter = "xoauth_requestor_id";
    public const string SignatureParameter = "oauth_signature";
    public const string BodyHashParameter = "oauth_body_hash";

    public static IReadOnlyDictionary<string, string> Parse(string? authorization)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(authorization) || !authorization.StartsWith("OAuth ", StringComparison.OrdinalIgnoreCase))
        {
            return parameters;
        }

        foreach (Match match in ParameterPattern().Matches(authorization["OAuth ".Length..]))
        {
            parameters[Uri.UnescapeDataString(match.Groups["key"].Value)] = Uri.UnescapeDataString(match.Groups["value"].Value);
        }

        return parameters;
    }

    public static string? RequestorId(string? authorization) =>
        Parse(authorization).GetValueOrDefault(RequestorIdParameter);

    [GeneratedRegex("""(?<key>[^\s=,]+)\s*=\s*"(?<value>[^"]*)""")]
    private static partial Regex ParameterPattern();
}
