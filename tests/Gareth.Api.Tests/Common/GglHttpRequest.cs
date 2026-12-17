namespace Gareth.Api.Tests.Common;

internal static class GglHttpRequest
{
    public const string EmptyBodyHash = "2jmj7l5rSw0yVb/vlWAYkK/YBwk=";

    public static HttpRequestMessage Signed(HttpMethod method, string url, string scheme = "http", string bodyHash = EmptyBodyHash)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.TryAddWithoutValidation("Authorization", AuthorizationFor(method, $"{scheme}://{url.Split("://")[1]}", bodyHash));

        return request;
    }

    private static string AuthorizationFor(HttpMethod method, string signedUrl, string bodyHash)
    {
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

        var query = string.Join('&', parameters.Select(parameter => $"{Encode(parameter.Key)}={Encode(parameter.Value)}"));
        parameters["oauth_signature"] = TestDevice.Sign($"{method}&{Encode(signedUrl)}&{Encode(query)}");

        return "OAuth " + string.Join(',', parameters.Select(parameter => $"{parameter.Key}=\"{Encode(parameter.Value)}\""));
    }

    private static string Encode(string value) => Uri.EscapeDataString(value);
}
