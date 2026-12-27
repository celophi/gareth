namespace Gareth.Domain.Notices;

public sealed record NoticeDraft(string? Title, string? Html, DateTimeOffset StartsAt, DateTimeOffset? EndsAt);
