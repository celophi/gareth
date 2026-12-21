using Gareth.Tools.Providers;

namespace Gareth.Tools.Tests.Common;

public sealed class StubWebProvider(Func<string, bool> answers, Func<SentWebRequest, WebReply>? replies = null) : IWebProvider
{
    public const string TodayCalendar = """{"weeksBack":0,"gameDate":"2026-12-14","events":[]}""";

    public List<SentWebRequest> Sent { get; } = [];

    public Task<bool> AnswersWithinAsync(string url, TimeSpan timeout, CancellationToken cancellationToken) => Task.FromResult(answers(url));

    public Task<WebReply> SendAsync(
        HttpMethod method, string url, IReadOnlyDictionary<string, string> headers, string? json, CancellationToken cancellationToken)
    {
        var sent = new SentWebRequest(method, url, headers, json);
        Sent.Add(sent);
        return Task.FromResult(replies?.Invoke(sent) ?? new WebReply(200, TodayCalendar));
    }
}
