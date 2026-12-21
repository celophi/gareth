using System.Net.Mime;
using System.Text;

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

    public async Task<WebReply> SendAsync(
        HttpMethod method, string url, IReadOnlyDictionary<string, string> headers, string? json, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);
        foreach (var (name, value) in headers)
        {
            request.Headers.Add(name, value);
        }

        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, MediaTypeNames.Application.Json);
        }

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            return new WebReply((int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            return new WebReply(0, exception.Message);
        }
    }
}
