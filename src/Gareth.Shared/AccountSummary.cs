namespace Gareth.Shared;

public sealed record AccountSummary(long? UserId, string XUid, string Uuid, string? Name, DateTimeOffset RegisteredAt);
