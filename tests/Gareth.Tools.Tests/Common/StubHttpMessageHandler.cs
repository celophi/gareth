using System.Net;

namespace Gareth.Tools.Tests.Common;

public sealed class StubHttpMessageHandler(params HttpStatusCode?[] responses) : HttpMessageHandler
{
    private int _next;

    public string ResponseBody { get; init; } = string.Empty;

    public List<(HttpRequestMessage Request, string? Body)> Received { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Received.Add((request, request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));
        if (_next == responses.Length)
        {
            await new TaskCompletionSource().Task.WaitAsync(cancellationToken);
        }

        return responses[_next++] is { } status
            ? new HttpResponseMessage(status) { Content = new StringContent(ResponseBody) }
            : throw new HttpRequestException("refused");
    }
}
