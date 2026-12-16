using System.Net;

namespace Gareth.Tools.Tests.Common;

public sealed class StubHttpMessageHandler(params HttpStatusCode?[] responses) : HttpMessageHandler
{
    private int _next;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (_next == responses.Length)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        return responses[_next++] is { } status ? new HttpResponseMessage(status) : throw new HttpRequestException("refused");
    }
}
