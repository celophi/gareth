using System.Net.Http.Headers;
using System.Text.Json;
using Gareth.Api.Protocol;

namespace Gareth.Api.Tests.Common;

public static class GameHttpClientExtensions
{
    public static Task<HttpResponseMessage> PostGameAsync<T>(this HttpClient httpClient, string path, T payload, string? playerId = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new ByteArrayContent(GameBodyCodec.Pack(JsonSerializer.SerializeToUtf8Bytes(payload, GameJson.Options))),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/game-body");

        if (playerId is not null)
        {
            request.Headers.Add("x-player-id", playerId);
        }

        return httpClient.SendAsync(request);
    }

    public static async Task<T> ReadGameContentAsAsync<T>(this HttpResponseMessage response) =>
        JsonSerializer.Deserialize<T>(GameBodyCodec.Unpack(await response.Content.ReadAsByteArrayAsync()), GameJson.Options)!;

    public static async Task ShouldBeOkWithGameResponseAsync<T>(this HttpResponseMessage response, T expected)
    {
        response.ShouldBeOk();

        var actual = await response.ReadGameContentAsAsync<T>();
        actual.Should().BeEquivalentTo(expected);
    }
}
