namespace Gareth.Application.Moderation;

public sealed record KeywordList(DateTimeOffset ListedAt, string Placeholder, IReadOnlyList<string> BlockedWords);
