namespace Gareth.Tools.Providers;

public interface IWebProvider
{
    Task<bool> AnswersWithinAsync(string url, TimeSpan timeout, CancellationToken cancellationToken);

    Task<WebReply> SendAsync(
        HttpMethod method, string url, IReadOnlyDictionary<string, string> headers, string? json, CancellationToken cancellationToken);
}
