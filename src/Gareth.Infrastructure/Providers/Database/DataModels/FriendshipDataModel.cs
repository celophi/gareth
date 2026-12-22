namespace Gareth.Infrastructure.Providers.Database.DataModels;

internal sealed record FriendshipDataModel
{
    public string Id { get; init; } = string.Empty;

    public string Pair { get; init; } = string.Empty;

    public long Applicant { get; init; }

    public long Target { get; init; }

    public long AppliedAt { get; init; }

    public long? ApprovedAt { get; init; }
}
