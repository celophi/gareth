using System.Globalization;
using System.Text;
using Gareth.Domain.Identity;

namespace Gareth.Api.Protocol;

public static class GameRequestSignature
{
    public const string SharedKey = "51TYQ0aqWTgsLn24";

    public static async Task<RequestSignature> ReadAsync(HttpRequest request)
    {
        request.EnableBuffering();
        using var body = new MemoryStream();
        await request.Body.CopyToAsync(body, request.HttpContext.RequestAborted);
        request.Body.Position = 0;

        return new RequestSignature(
            request.Headers[GameHeaders.Signature].FirstOrDefault(),
            [ContentOf(request.Headers, body.ToArray())]);
    }

    public static DateTimeOffset? SentAt(HttpRequest request) =>
        long.TryParse(
            request.Headers[GameHeaders.ClientTimestamp].FirstOrDefault(),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var seconds)
        && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds()
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;

    public static byte[] ContentOf(IHeaderDictionary headers, byte[] body)
    {
        string?[] prefix =
        [
            headers[GameHeaders.PlayerId].FirstOrDefault(),
            SharedKey,
            headers[GameHeaders.ClientVersion].FirstOrDefault(),
            headers[GameHeaders.AssetVersion].FirstOrDefault(),
            headers[GameHeaders.ClientTimestamp].FirstOrDefault(),
            headers[GameHeaders.MessageId].FirstOrDefault(),
        ];

        return Encoding.ASCII.GetBytes(Convert.ToBase64String([.. Encoding.UTF8.GetBytes(string.Concat(prefix)), .. body]));
    }
}
