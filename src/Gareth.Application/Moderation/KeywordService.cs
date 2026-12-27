namespace Gareth.Application.Moderation;

internal sealed class KeywordService(TimeProvider timeProvider) : IKeywordService
{
    public KeywordList List(string placeholder, IReadOnlyList<string> blockedWords) =>
        new(timeProvider.GetUtcNow(), placeholder, blockedWords);
}
