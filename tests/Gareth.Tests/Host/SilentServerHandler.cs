namespace Gareth.Tests.Host;

public sealed class SilentServerHandler : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var never = new TaskCompletionSource<HttpResponseMessage>();
        await using var cancelled = cancellationToken.Register(() => never.TrySetCanceled(cancellationToken));

        return await never.Task;
    }
}
