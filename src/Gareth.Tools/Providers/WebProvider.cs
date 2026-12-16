namespace Gareth.Tools.Providers;

public sealed class WebProvider(HttpClient client) : IWebProvider
{
    private static readonly TimeSpan PauseBetweenTries = TimeSpan.FromMilliseconds(500);

    public async Task<bool> AnswersWithinAsync(string url, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        while (true)
        {
            try
            {
                using var response = await client.GetAsync(url, deadline.Token);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                await Task.Delay(PauseBetweenTries, deadline.Token);
            }
            catch (HttpRequestException)
            {
                await Task.Delay(PauseBetweenTries, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return false;
            }
        }
    }
}
