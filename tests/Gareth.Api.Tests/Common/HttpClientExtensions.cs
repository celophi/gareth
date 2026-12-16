namespace Gareth.Api.Tests.Common;

public static class HttpClientExtensions
{
    public const int PatchedClientPadding = 16;

    public static string SlashPadded(this HttpClient httpClient, string path) =>
        httpClient.BaseAddress!.GetLeftPart(UriPartial.Authority) + new string('/', PatchedClientPadding) + path.TrimStart('/');
}
