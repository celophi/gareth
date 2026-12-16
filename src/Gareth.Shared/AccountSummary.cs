namespace Gareth.Shared;

public record AccountSummary(long? UserId, string XUid, string Uuid, string? Name, DateTimeOffset RegisteredAt);
