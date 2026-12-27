namespace Gareth.Application.Moderation;

public interface IKeywordService
{
    KeywordList List(string placeholder, IReadOnlyList<string> blockedWords);
}
