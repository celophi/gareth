namespace Gareth.Domain.Identity;

public sealed record DataTransferVerification(string Token, GglUuid Uuid, DateTimeOffset VerifiedAt);
