using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Gareth.Api.Tests.Common;

internal static class GglHttpRequest
{
    public const string EmptyBodyHash = "2jmj7l5rSw0yVb/vlWAYkK/YBwk=";

    [SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "The client's OAuth 1.0 header hashes the body with SHA-1.")]
    public static string BodyHashOf(byte[] body) => Convert.ToBase64String(SHA1.HashData(body));

    public static HttpRequestMessage Signed(
        HttpMethod method,
        string url,
        string scheme = "http",
        string bodyHash = EmptyBodyHash,
        bool queryInUrl = false)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.TryAddWithoutValidation(
            "Authorization", AuthorizationFor(method, $"{scheme}://{url.Split("://")[1]}", bodyHash, queryInUrl));

        return request;
    }

    private static string AuthorizationFor(HttpMethod method, string signedUrl, string bodyHash, bool queryInUrl)
    {
        var signed = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (!queryInUrl && signedUrl.Split('?') is [var path, var query])
        {
            signedUrl = path;
            foreach (var pair in query.Split('&'))
            {
                var parts = pair.Split('=');
                signed[Uri.UnescapeDataString(parts[0])] = Uri.UnescapeDataString(parts[1]);
            }
        }

        var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["oauth_body_hash"] = bodyHash,
            ["oauth_consumer_key"] = Defaults.AppId,
            ["oauth_nonce"] = "-2771374625368854428",
            ["oauth_signature_method"] = "RSA-SHA1",
            ["oauth_timestamp"] = "1797154200",
            ["oauth_version"] = "1.0",
            ["xoauth_requestor_id"] = Defaults.Uuid,
        };

        foreach (var (key, value) in parameters)
        {
            signed[key] = value;
        }

        var normalized = string.Join('&', signed.Select(parameter => $"{Encode(parameter.Key)}={Encode(parameter.Value)}"));
        parameters["oauth_signature"] = TestDevice.Sign($"{method}&{Encode(signedUrl)}&{Encode(normalized)}");

        return "OAuth " + string.Join(',', parameters.Select(parameter => $"{parameter.Key}=\"{Encode(parameter.Value)}\""));
    }

    private static string Encode(string value) => Uri.EscapeDataString(value);
}
