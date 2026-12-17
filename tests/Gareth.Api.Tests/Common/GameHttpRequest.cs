using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Gareth.Api.Protocol;

namespace Gareth.Api.Tests.Common;

internal static class GameHttpRequest
{
    private const string Now = "1797154200";
    private const string ClientVersion = "1.13.1";
    private const string AssetVersion = "1fd45abed3086babd285ed7dc74a1f26";
    private const string SharedKey = "51TYQ0aqWTgsLn24";

    private static long _lastMessageId = Defaults.UtcNowUnixSeconds;

    public static HttpRequestMessage Signed<T>(string path, T payload, string? playerId, string timestamp = Now) =>
        Signed(path, GameBodyCodec.Pack(JsonSerializer.SerializeToUtf8Bytes(payload, GameJson.Options)), playerId, timestamp);

    public static HttpRequestMessage Signed(string path, byte[] body, string? playerId, string timestamp = Now)
    {
        var messageId = Interlocked.Increment(ref _lastMessageId).ToString(CultureInfo.InvariantCulture);

        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/game-body");
        request.Headers.Add("x-client-version", ClientVersion);
        request.Headers.Add("x-asset-version", AssetVersion);
        request.Headers.Add("x-client-timestamp", timestamp);
        request.Headers.Add("x-msgid", messageId);
        request.Headers.Add("x-signature", TestDevice.Sign(ContentOf(playerId, timestamp, messageId, body)));

        if (playerId is not null)
        {
            request.Headers.Add("x-player-id", playerId);
        }

        return request;
    }

    public static async Task<HttpRequestMessage> CopyAsync(this HttpRequestMessage request)
    {
        var copy = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Content = new ByteArrayContent(await request.Content!.ReadAsByteArrayAsync()),
        };

        foreach (var header in request.Content.Headers)
        {
            copy.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        foreach (var header in request.Headers)
        {
            copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return copy;
    }

    public static void ReplaceHeader(this HttpRequestMessage request, string name, string? value)
    {
        request.Headers.Remove(name);

        if (value is not null)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }
    }

    private static byte[] ContentOf(string? playerId, string timestamp, string messageId, byte[] body) =>
        Encoding.ASCII.GetBytes(Convert.ToBase64String(
        [
            .. Encoding.UTF8.GetBytes(playerId + SharedKey + ClientVersion + AssetVersion + timestamp + messageId),
            .. body,
        ]));
}
