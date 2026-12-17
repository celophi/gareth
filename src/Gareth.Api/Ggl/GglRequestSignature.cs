using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using Gareth.Api.Protocol;
using Gareth.Domain.Identity;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace Gareth.Api.Ggl;

public static class GglRequestSignature
{
    private static readonly string[] ClientSchemes = ["http", "https"];

    [SuppressMessage("Security", "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "The client's OAuth 1.0 header hashes the body with SHA-1, so the server has to do the same.")]
    public static async Task<RequestSignature> ReadAsync(HttpRequest request)
    {
        var parameters = OAuthHeader.Parse(request.Headers[HeaderNames.Authorization]);
        var path = request.HttpContext.Features.GetRequiredFeature<PathAsSent>().Value;
        var bodyHash = Convert.ToBase64String(await SHA1.HashDataAsync(request.Body, request.HttpContext.RequestAborted));

        return new RequestSignature(
            parameters.GetValueOrDefault(OAuthHeader.SignatureParameter),
            parameters.GetValueOrDefault(OAuthHeader.BodyHashParameter) == bodyHash
                ? [.. ClientSchemes.Select(scheme => ContentOf(request.Method, $"{scheme}://{request.Host.Value}{path}", parameters))]
                : []);
    }

    public static byte[] ContentOf(string method, string url, IReadOnlyDictionary<string, string> parameters)
    {
        var signed = parameters
            .Where(parameter => parameter.Key != OAuthHeader.SignatureParameter)
            .OrderBy(parameter => parameter.Key, StringComparer.Ordinal)
            .Select(parameter => $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}");

        return Encoding.UTF8.GetBytes($"{method}&{Uri.EscapeDataString(url)}&{Uri.EscapeDataString(string.Join('&', signed))}");
    }
}
